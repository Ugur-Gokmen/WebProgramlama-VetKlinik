using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using VetKlinik.Api;
using VetKlinik.Controllers;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Tests;

public class IdorGuvenlikTests
{
    private sealed class SabitSaat(DateTimeOffset simdi) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => simdi;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private sealed class TestEnv : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "VetKlinik";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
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
        servisler.AddScoped<HayvanServisi>();
        servisler.AddScoped<AsiServisi>();
        servisler.AddScoped<HizmetServisi>();
        servisler.AddScoped<VeterinerServisi>();
        servisler.AddScoped<RandevuServisi>();
        servisler.AddScoped<FotoServisi>();

        var saglayici = servisler.BuildServiceProvider();
        using var kapsam = saglayici.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        await db.Database.MigrateAsync();
        await VeriTohumu.CalistirAsync(kapsam.ServiceProvider);

        return (saglayici, baglanti);
    }

    private static ControllerContext KullaniciCtx(string userId, params string[] roller)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };
        foreach (var r in roller)
            claims.Add(new Claim(ClaimTypes.Role, r));
        return new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
            }
        };
    }

    [Fact]
    public async Task Uye_baskasinin_hayvan_asi_ve_randevusuna_mvc_api_ve_mcp_uzerinden_erisemez()
    {
        var (saglayici, baglanti) = await HazirlaAsync();
        using var _ = baglanti;
        using var __ = saglayici;
        using var kapsam = saglayici.CreateScope();

        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var kullanicilar = kapsam.ServiceProvider.GetRequiredService<UserManager<UygulamaKullanicisi>>();
        var hayvanServisi = kapsam.ServiceProvider.GetRequiredService<HayvanServisi>();
        var asiServisi = kapsam.ServiceProvider.GetRequiredService<AsiServisi>();
        var hizmetServisi = kapsam.ServiceProvider.GetRequiredService<HizmetServisi>();
        var veterinerServisi = kapsam.ServiceProvider.GetRequiredService<VeterinerServisi>();
        var randevuServisi = kapsam.ServiceProvider.GetRequiredService<RandevuServisi>();
        var fotoServisi = kapsam.ServiceProvider.GetRequiredService<FotoServisi>();
        var saat = kapsam.ServiceProvider.GetRequiredService<TimeProvider>();

        // Üye B: tohumlanan uye@patiev.local (Pamuk ve aşıları bu üyeye ait)
        var uyeB = await db.Users.FirstAsync(u => u.Email == "uye@patiev.local");
        var hayvanB = await db.EvcilHayvanlar.Include(h => h.AsiKayitlari).FirstAsync(h => h.SahipId == uyeB.Id);
        var asiB = hayvanB.AsiKayitlari.First();
        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Muayene");
        var elif = await db.Veterinerler.FirstAsync(v => v.AdSoyad.Contains("Elif"));
        var mert = await db.Veterinerler.FirstAsync(v => v.AdSoyad.Contains("Mert"));

        var randevuB = await randevuServisi.OlusturAsync(uyeB.Id, hayvanB.Id, muayene.Id, elif.Id, new DateTime(2026, 12, 2, 10, 0, 0));
        Assert.True(randevuB.Basarili);

        // Üye A: yeni bir üye oluştur
        var uyeA = new UygulamaKullanicisi { UserName = "saldirgan@test.local", Email = "saldirgan@test.local", AdSoyad = "Üye A" };
        await kullanicilar.CreateAsync(uyeA, "123");
        await kullanicilar.AddToRoleAsync(uyeA, "Uye");

        // 1. MVC HayvanlarController IDOR testleri
        var hayvanCtrl = new HayvanlarController(hayvanServisi, fotoServisi, new TestEnv(), saat)
        {
            ControllerContext = KullaniciCtx(uyeA.Id, "Uye")
        };
        Assert.IsType<NotFoundResult>(await hayvanCtrl.Detay(hayvanB.Id));
        Assert.IsType<NotFoundResult>(await hayvanCtrl.Duzenle(hayvanB.Id));
        Assert.IsType<NotFoundResult>(await hayvanCtrl.Duzenle(hayvanB.Id, new HayvanFormViewModel { Id = hayvanB.Id, Ad = "Hack", Tur = "Kedi", Irk = "Tekir", Kilo = 3m }));
        Assert.IsType<NotFoundResult>(await hayvanCtrl.Sil(hayvanB.Id));
        Assert.NotNull(await db.EvcilHayvanlar.FindAsync(hayvanB.Id));

        // 2. MVC AsilarController IDOR testleri
        var asiCtrl = new AsilarController(asiServisi, hayvanServisi)
        {
            ControllerContext = KullaniciCtx(uyeA.Id, "Uye")
        };
        Assert.IsType<NotFoundResult>(await asiCtrl.Ekle(hayvanB.Id));
        Assert.IsType<NotFoundResult>(await asiCtrl.Ekle(new AsiFormViewModel { EvcilHayvanId = hayvanB.Id, AsiAdi = "Sahte" }));
        Assert.IsType<NotFoundResult>(await asiCtrl.Duzenle(asiB.Id));
        Assert.IsType<NotFoundResult>(await asiCtrl.Duzenle(asiB.Id, new AsiFormViewModel { Id = asiB.Id, EvcilHayvanId = hayvanB.Id, AsiAdi = "Sahte" }));
        Assert.IsType<NotFoundResult>(await asiCtrl.Sil(asiB.Id));
        Assert.NotNull(await db.AsiKayitlari.FindAsync(asiB.Id));

        // 3. MVC RandevularController IDOR testleri
        var randevuCtrl = new RandevularController(randevuServisi, hayvanServisi, hizmetServisi, veterinerServisi)
        {
            ControllerContext = KullaniciCtx(uyeA.Id, "Uye")
        };
        Assert.IsType<NotFoundResult>(await randevuCtrl.Detay(randevuB.Id!.Value));
        Assert.IsType<NotFoundResult>(await randevuCtrl.Iptal(randevuB.Id!.Value));
        var sahteRandevu = await randevuCtrl.Olustur(new RandevuOlusturViewModel
        {
            EvcilHayvanId = hayvanB.Id,
            HizmetId = muayene.Id,
            VeterinerId = elif.Id,
            Baslangic = new DateTime(2026, 12, 2, 12, 0, 0)
        });
        Assert.IsType<ViewResult>(sahteRandevu);
        Assert.Equal(1, await db.Randevular.CountAsync());

        // 4. MVC VeterinerPanelController IDOR (Mert, Elif'in randevusunu yönetemez)
        var vetCtrl = new VeterinerPanelController(randevuServisi)
        {
            ControllerContext = KullaniciCtx(mert.KullaniciId, "Veteriner")
        };
        Assert.IsType<NotFoundResult>(await vetCtrl.Detay(randevuB.Id!.Value));
        Assert.IsType<NotFoundResult>(await vetCtrl.Onayla(randevuB.Id!.Value));
        Assert.IsType<NotFoundResult>(await vetCtrl.Reddet(randevuB.Id!.Value));
        Assert.IsType<NotFoundResult>(await vetCtrl.MuayeneNotu(randevuB.Id!.Value, "Yetkisiz not"));

        // 5. REST API IDOR testleri
        var hayvanApi = new HayvanlarApiController(asiServisi, hayvanServisi)
        {
            ControllerContext = KullaniciCtx(uyeA.Id, "Uye")
        };
        Assert.IsType<NotFoundResult>((await hayvanApi.AsiGecmisi(hayvanB.Id)).Result);

        var randevuApi = new RandevularApiController(randevuServisi)
        {
            ControllerContext = KullaniciCtx(uyeA.Id, "Uye")
        };
        Assert.IsType<NotFoundResult>((await randevuApi.Detay(randevuB.Id!.Value)).Result);
        Assert.IsType<BadRequestObjectResult>((await randevuApi.Olustur(new RandevuOlusturIstekDto
        {
            EvcilHayvanId = hayvanB.Id,
            HizmetId = muayene.Id,
            VeterinerId = elif.Id,
            Baslangic = new DateTime(2026, 12, 2, 12, 0, 0)
        })).Result);

        // 6. MCP IDOR testi
        var accessorA = new HttpContextAccessor { HttpContext = KullaniciCtx(uyeA.Id, "Uye").HttpContext };
        var mcpA = new KlinikMcpAraclari(accessorA, hizmetServisi, hayvanServisi, asiServisi, randevuServisi);
        Assert.Equal("[]", await mcpA.evcil_hayvanlarim());
        Assert.Contains("yok", await mcpA.asi_takvimi(hayvanB.Ad));
        Assert.Contains("yok", await mcpA.randevu_olustur(hayvanB.Ad, muayene.Id, elif.Id, "2026-12-02 12:00"));
    }
}
