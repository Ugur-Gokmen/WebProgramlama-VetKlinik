using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VetKlinik.Api;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Tests;

public class ApiVeRaporTests
{
    private sealed class SabitSaat(DateTimeOffset simdi) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => simdi;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private sealed class SabitOptionsMonitor : IOptionsMonitor<AuthenticationSchemeOptions>
    {
        private readonly AuthenticationSchemeOptions _secenek = new();
        public AuthenticationSchemeOptions CurrentValue => _secenek;
        public AuthenticationSchemeOptions Get(string? name) => _secenek;
        public IDisposable? OnChange(Action<AuthenticationSchemeOptions, string?> listener) => null;
    }

    private static async Task<(ServiceProvider Saglayici, SqliteConnection Baglanti)> HazirlaAsync()
    {
        var baglanti = new SqliteConnection("Data Source=:memory:");
        await baglanti.OpenAsync();

        var servisler = new ServiceCollection();
        servisler.AddLogging();
        servisler.AddDbContext<UygulamaDbContext>(o => o.UseSqlite(baglanti));
        servisler.AddIdentity<UygulamaKullanicisi, IdentityRole>(o =>
            {
                o.Password.RequireDigit = false;
                o.Password.RequireLowercase = false;
                o.Password.RequireUppercase = false;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequiredLength = 3;
                o.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<UygulamaDbContext>();

        servisler.AddSingleton<TimeProvider>(new SabitSaat(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)));
        servisler.AddScoped<RandevuServisi>();
        servisler.AddScoped<VeterinerServisi>();
        servisler.AddScoped<HayvanServisi>();
        servisler.AddScoped<AsiServisi>();
        servisler.AddScoped<RaporServisi>();
        servisler.AddScoped<ApiAnahtarServisi>();

        var saglayici = servisler.BuildServiceProvider();
        using var kapsam = saglayici.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        await db.Database.MigrateAsync();
        await VeriTohumu.CalistirAsync(kapsam.ServiceProvider);

        return (saglayici, baglanti);
    }

    private static ClaimsPrincipal KullaniciPrincipal(string userId, params string[] roller)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };
        foreach (var r in roller)
            claims.Add(new Claim(ClaimTypes.Role, r));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    [Fact]
    public async Task Veterinerler_hayvan_asi_randevu_ve_rapor_api_uclari_dto_ve_dogru_durum_kodlari_doner()
    {
        var (saglayici, baglanti) = await HazirlaAsync();
        using var _ = baglanti;
        using var __ = saglayici;
        using var kapsam = saglayici.CreateScope();

        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var vetServis = kapsam.ServiceProvider.GetRequiredService<VeterinerServisi>();
        var randevuServis = kapsam.ServiceProvider.GetRequiredService<RandevuServisi>();
        var asiServis = kapsam.ServiceProvider.GetRequiredService<AsiServisi>();
        var hayvanServis = kapsam.ServiceProvider.GetRequiredService<HayvanServisi>();
        var raporServis = kapsam.ServiceProvider.GetRequiredService<RaporServisi>();

        var pamuk = await db.EvcilHayvanlar.FirstAsync(h => h.Ad == "Pamuk");
        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Muayene");
        var kisir = await db.Hizmetler.FirstAsync(h => h.Ad == "Kısırlaştırma");
        var elif = await db.Veterinerler.FirstAsync(v => v.AdSoyad.Contains("Elif"));
        var mert = await db.Veterinerler.FirstAsync(v => v.AdSoyad.Contains("Mert"));

        // 1. Veterinerler API (LINQ filtre + 400 / 200)
        var vetApi = new VeterinerlerApiController(vetServis, randevuServis);
        var cerrahiSonuc = await vetApi.TumunuGetir(uzmanlik: "Cerrahi");
        var cerrahiOk = Assert.IsType<OkObjectResult>(cerrahiSonuc.Result);
        var cerrahiListe = Assert.IsType<List<VeterinerDto>>(cerrahiOk.Value);
        Assert.Single(cerrahiListe);
        Assert.Contains("Mert", cerrahiListe[0].AdSoyad);

        var gecersizUygun = await vetApi.UygunGetir(muayene.Id, null);
        Assert.IsType<BadRequestObjectResult>(gecersizUygun.Result);

        var uygunSonuc = await vetApi.UygunGetir(kisir.Id, new DateTime(2026, 12, 2));
        var uygunOk = Assert.IsType<OkObjectResult>(uygunSonuc.Result);
        var uygunListe = Assert.IsType<List<VeterinerDto>>(uygunOk.Value);
        Assert.Single(uygunListe);
        Assert.NotEmpty(uygunListe[0].KlinikAdi);
        Assert.NotEmpty(uygunListe[0].Hizmetler);

        // 2. Hayvanlar API (200 sahibi için, 404 başkası için)
        var hayvanApi = new HayvanlarApiController(asiServis, hayvanServis)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = KullaniciPrincipal(pamuk.SahipId, "Uye") } }
        };
        var asiOk = Assert.IsType<OkObjectResult>((await hayvanApi.AsiGecmisi(pamuk.Id)).Result);
        var asiDto = Assert.IsType<AsiTakvimDto>(asiOk.Value);
        Assert.Equal("Pamuk", asiDto.HayvanAdi);

        hayvanApi.ControllerContext.HttpContext.User = KullaniciPrincipal("baska-uye", "Uye");
        Assert.IsType<NotFoundResult>((await hayvanApi.AsiGecmisi(pamuk.Id)).Result);

        // 3. Randevular API (201 Created, 400 Çakışma, 404 Başkasının kaydı)
        var randevuApi = new RandevularApiController(randevuServis)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = KullaniciPrincipal(pamuk.SahipId, "Uye") } }
        };
        var olusturSonuc = await randevuApi.Olustur(new RandevuOlusturIstekDto
        {
            EvcilHayvanId = pamuk.Id,
            HizmetId = muayene.Id,
            VeterinerId = elif.Id,
            Baslangic = new DateTime(2026, 12, 2, 10, 0, 0)
        });
        var created = Assert.IsType<CreatedAtActionResult>(olusturSonuc.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        var olusanDto = Assert.IsType<RandevuDto>(created.Value);
        Assert.Equal("Bekliyor", olusanDto.Durum);

        // Çakışma -> 400 BadRequest
        var cakisanSonuc = await randevuApi.Olustur(new RandevuOlusturIstekDto
        {
            EvcilHayvanId = pamuk.Id,
            HizmetId = muayene.Id,
            VeterinerId = elif.Id,
            Baslangic = new DateTime(2026, 12, 2, 10, 0, 0)
        });
        Assert.IsType<BadRequestObjectResult>(cakisanSonuc.Result);

        // Başka üye randevu detayına erişemez -> 404
        randevuApi.ControllerContext.HttpContext.User = KullaniciPrincipal("baska-uye", "Uye");
        Assert.IsType<NotFoundResult>((await randevuApi.Detay(olusanDto.Id)).Result);

        // Reddedilen bir randevu ciroya dahil edilmemeli
        var redRandevu = await randevuServis.OlusturAsync(pamuk.SahipId, pamuk.Id, kisir.Id, mert.Id, new DateTime(2026, 12, 3, 10, 0, 0));
        await randevuServis.DurumDegistirAsync(redRandevu.Id!.Value, mert.KullaniciId, false, RandevuDurumu.Reddedildi);

        // 4. Raporlar API (SQLite decimal ciro + tarih filtresi + 400 geçersiz aralık)
        var raporApi = new RaporlarApiController(raporServis);
        Assert.IsType<BadRequestObjectResult>((await raporApi.HizmetOzeti(new DateTime(2026, 12, 5), new DateTime(2026, 12, 1))).Result);

        var raporOk = Assert.IsType<OkObjectResult>((await raporApi.HizmetOzeti(new DateTime(2026, 12, 1), new DateTime(2026, 12, 31))).Result);
        var ozet = Assert.IsType<List<HizmetOzetDto>>(raporOk.Value);
        Assert.Single(ozet);
        Assert.Equal("Muayene", ozet[0].HizmetAdi);
        Assert.Equal(1, ozet[0].RandevuSayisi);
        Assert.Equal(500m, ozet[0].Ciro);
    }

    [Fact]
    public async Task Api_anahtari_uretilir_ve_bearer_dogrulamasi_calisir()
    {
        var (saglayici, baglanti) = await HazirlaAsync();
        using var _ = baglanti;
        using var __ = saglayici;
        using var kapsam = saglayici.CreateScope();

        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var kullanicilar = kapsam.ServiceProvider.GetRequiredService<UserManager<UygulamaKullanicisi>>();
        var anahtarServisi = kapsam.ServiceProvider.GetRequiredService<ApiAnahtarServisi>();

        var admin = await kullanicilar.FindByEmailAsync(VeriTohumu.AdminEposta);
        Assert.NotNull(admin);

        var hamAnahtar = await anahtarServisi.YeniAnahtarUretAsync(admin!.Id);
        Assert.False(string.IsNullOrWhiteSpace(hamAnahtar));

        var handler = new ApiKeyAuthenticationHandler(
            new SabitOptionsMonitor(),
            NullLoggerFactory.Instance,
            UrlEncoder.Default,
            db,
            kullanicilar);

        var ctx = new DefaultHttpContext();
        ctx.Request.Headers.Authorization = $"Bearer {hamAnahtar}";
        await handler.InitializeAsync(new AuthenticationScheme(ApiKeyAuthenticationHandler.SemaAdi, null, typeof(ApiKeyAuthenticationHandler)), ctx);
        var sonuc = await handler.AuthenticateAsync();

        Assert.True(sonuc.Succeeded);
        Assert.Equal(admin.Id, sonuc.Principal!.IdAl());
        Assert.True(sonuc.Principal!.IsInRole("Admin"));

        // Geçersiz anahtar reddedilmeli
        var hataliHandler = new ApiKeyAuthenticationHandler(
            new SabitOptionsMonitor(),
            NullLoggerFactory.Instance,
            UrlEncoder.Default,
            db,
            kullanicilar);
        var hataliCtx = new DefaultHttpContext();
        hataliCtx.Request.Headers.Authorization = "Bearer gecersiz-anahtar";
        await hataliHandler.InitializeAsync(new AuthenticationScheme(ApiKeyAuthenticationHandler.SemaAdi, null, typeof(ApiKeyAuthenticationHandler)), hataliCtx);
        var hataliSonuc = await hataliHandler.AuthenticateAsync();
        Assert.False(hataliSonuc.Succeeded);
    }
}
