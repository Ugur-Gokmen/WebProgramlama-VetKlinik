using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Tests;

public class McpAraclariTests
{
    private sealed class SabitSaat(DateTimeOffset simdi) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => simdi;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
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
        servisler.AddScoped<HizmetServisi>();
        servisler.AddScoped<HayvanServisi>();
        servisler.AddScoped<AsiServisi>();
        servisler.AddScoped<RandevuServisi>();

        var saglayici = servisler.BuildServiceProvider();
        using var kapsam = saglayici.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        await db.Database.MigrateAsync();
        await VeriTohumu.CalistirAsync(kapsam.ServiceProvider);

        return (saglayici, baglanti);
    }

    private static IHttpContextAccessor HttpAccessor(string? userId)
    {
        var ctx = new DefaultHttpContext();
        if (!string.IsNullOrEmpty(userId))
        {
            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "ApiKey");
            ctx.User = new ClaimsPrincipal(identity);
        }
        return new HttpContextAccessor { HttpContext = ctx };
    }

    private static KlinikMcpAraclari AraclariOlustur(IServiceProvider sp, string? userId) => new(
        HttpAccessor(userId),
        sp.GetRequiredService<HizmetServisi>(),
        sp.GetRequiredService<HayvanServisi>(),
        sp.GetRequiredService<AsiServisi>(),
        sp.GetRequiredService<RandevuServisi>());

    [Fact]
    public async Task Mcp_araclari_sadece_cagiran_kullanicinin_verisini_doner_ve_ayni_isimde_tahmin_etmez()
    {
        var (saglayici, baglanti) = await HazirlaAsync();
        using var _ = baglanti;
        using var __ = saglayici;
        using var kapsam = saglayici.CreateScope();

        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var uye = await db.Users.FirstAsync(u => u.Email == "uye@patiev.local");
        var diger = new UygulamaKullanicisi { Id = "diger-uye", UserName = "diger@test.local", Email = "diger@test.local", AdSoyad = "Diğer Üye" };
        db.Users.Add(diger);
        await db.SaveChangesAsync();

        // Giriş yapılmamış çağrı engellenir.
        var anonim = AraclariOlustur(kapsam.ServiceProvider, null);
        Assert.Contains("Giriş yapılmamış", await anonim.evcil_hayvanlarim());
        Assert.Contains("Giriş yapılmamış", await anonim.asi_takvimi("Pamuk"));
        Assert.Contains("Giriş yapılmamış", await anonim.randevu_olustur("Pamuk", 1, 1, "2026-12-02 10:00"));

        // Başka kullanıcı Pamuk'un aşı takvimine erişemez.
        var digerArac = AraclariOlustur(kapsam.ServiceProvider, diger.Id);
        Assert.Contains("yok", await digerArac.asi_takvimi("Pamuk"));

        // Aynı isimde ikinci bir Pamuk eklenirse tahmin etmez, seçenekleri döndürür.
        db.EvcilHayvanlar.Add(new EvcilHayvan
        {
            SahipId = uye.Id,
            Ad = "Pamuk",
            Tur = "Köpek",
            Irk = "Terrier",
            DogumTarihi = new DateTime(2024, 1, 1),
            Kilo = 5m
        });
        await db.SaveChangesAsync();

        var uyeArac = AraclariOlustur(kapsam.ServiceProvider, uye.Id);
        var asiYanit = await uyeArac.asi_takvimi("Pamuk");
        Assert.Contains("tahmin edilmedi", asiYanit);
        Assert.Contains("Terrier", asiYanit);

        var randevuCoklu = await uyeArac.randevu_olustur("Pamuk", 1, 1, "2026-12-02 10:00");
        Assert.Contains("tahmin edilmedi", randevuCoklu);
    }

    [Fact]
    public async Task Mcp_araclari_hizmet_slot_asi_ve_randevu_olusturma_akisi_calisir()
    {
        var (saglayici, baglanti) = await HazirlaAsync();
        using var _ = baglanti;
        using var __ = saglayici;
        using var kapsam = saglayici.CreateScope();

        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var uye = await db.Users.FirstAsync(u => u.Email == "uye@patiev.local");
        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Muayene");
        var elif = await db.Veterinerler.FirstAsync(v => v.AdSoyad.Contains("Elif"));

        var arac = AraclariOlustur(kapsam.ServiceProvider, uye.Id);

        var hizmetlerJson = await arac.hizmetleri_listele();
        using (var doc = JsonDocument.Parse(hizmetlerJson))
            Assert.True(doc.RootElement.GetArrayLength() >= 5);

        var slotlarJson = await arac.uygun_saatler(muayene.Id, "2026-12-02");
        Assert.Contains("Elif", slotlarJson);

        var asiJson = await arac.asi_takvimi("Pamuk");
        Assert.Contains("Karma", asiJson);

        var olustur = await arac.randevu_olustur("Pamuk", muayene.Id, elif.Id, "2026-12-02 10:00");
        Assert.Contains("Randevu oluşturuldu", olustur);

        // Aynı saate ikinci randevuda Türkçe çakışma nedeni dönmeli
        var cakisma = await arac.randevu_olustur("Karabaş", muayene.Id, elif.Id, "2026-12-02 10:00");
        Assert.Contains("çakışma", cakisma);
    }
}
