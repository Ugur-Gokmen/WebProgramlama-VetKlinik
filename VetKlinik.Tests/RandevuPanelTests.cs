using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Tests;

public class RandevuPanelTests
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

        servisler.AddSingleton<TimeProvider>(new SabitSaat(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero)));
        servisler.AddScoped<RandevuServisi>();

        var saglayici = servisler.BuildServiceProvider();
        using var kapsam = saglayici.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        await db.Database.MigrateAsync();
        await VeriTohumu.CalistirAsync(kapsam.ServiceProvider);

        return (saglayici, baglanti);
    }

    [Fact]
    public async Task Veteriner_yalnizca_kendi_randevusunu_onaylar_ve_muayene_notu_yazar()
    {
        var (saglayici, baglanti) = await HazirlaAsync();
        using var _ = baglanti;
        using var __ = saglayici;
        using var kapsam = saglayici.CreateScope();

        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var servis = kapsam.ServiceProvider.GetRequiredService<RandevuServisi>();

        var pamuk = await db.EvcilHayvanlar.FirstAsync();
        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Muayene");
        var elif = await db.Veterinerler.FirstAsync(v => v.AdSoyad.Contains("Elif"));
        var mert = await db.Veterinerler.FirstAsync(v => v.AdSoyad.Contains("Mert"));

        var olustur = await servis.OlusturAsync(pamuk.SahipId, pamuk.Id, muayene.Id, elif.Id, new DateTime(2026, 12, 2, 11, 0, 0));
        Assert.True(olustur.Basarili);
        var randevuId = olustur.Id!.Value;

        // Mert başka hekimin randevusunu göremez ve onaylayamaz.
        Assert.Null(await servis.VeterinerRandevuGetirAsync(randevuId, mert.KullaniciId, false));
        var mertOnay = await servis.DurumDegistirAsync(randevuId, mert.KullaniciId, false, RandevuDurumu.Onaylandi);
        Assert.False(mertOnay.Basarili);

        // Bekliyor durumundayken muayene notu girilemez.
        var erkenNot = await servis.MuayeneNotuEkleAsync(randevuId, elif.KullaniciId, false, "Erken not");
        Assert.False(erkenNot.Basarili);

        // Elif kendi randevusunu onaylar ve muayene notu girince randevu Tamamlandi olur.
        var elifOnay = await servis.DurumDegistirAsync(randevuId, elif.KullaniciId, false, RandevuDurumu.Onaylandi);
        Assert.True(elifOnay.Basarili);

        var notSonuc = await servis.MuayeneNotuEkleAsync(randevuId, elif.KullaniciId, false, "Genel durumu iyi, iştahı normal.");
        Assert.True(notSonuc.Basarili);

        var guncel = await servis.UyeRandevuGetirAsync(randevuId, pamuk.SahipId);
        Assert.NotNull(guncel);
        Assert.Equal(RandevuDurumu.Tamamlandi, guncel!.Durum);
        Assert.Equal("Genel durumu iyi, iştahı normal.", guncel.MuayeneNotu?.NotMetni);
    }

    [Fact]
    public async Task Uye_kendi_randevusunu_iptal_edebilir_baskasinin_randevusuna_erisemez()
    {
        var (saglayici, baglanti) = await HazirlaAsync();
        using var _ = baglanti;
        using var __ = saglayici;
        using var kapsam = saglayici.CreateScope();

        var db = kapsam.ServiceProvider.GetRequiredService<UygulamaDbContext>();
        var servis = kapsam.ServiceProvider.GetRequiredService<RandevuServisi>();

        var pamuk = await db.EvcilHayvanlar.FirstAsync();
        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Muayene");
        var elif = await db.Veterinerler.FirstAsync(v => v.AdSoyad.Contains("Elif"));

        var olustur = await servis.OlusturAsync(pamuk.SahipId, pamuk.Id, muayene.Id, elif.Id, new DateTime(2026, 12, 2, 14, 0, 0));
        Assert.True(olustur.Basarili);
        var randevuId = olustur.Id!.Value;

        // Farklı bir üye aynı randevuyu göremez veya iptal edemez.
        Assert.Null(await servis.UyeRandevuGetirAsync(randevuId, "baska-uye-id"));
        var yabanciIptal = await servis.IptalEtAsync(randevuId, "baska-uye-id");
        Assert.False(yabanciIptal.Basarili);

        // Gerçek sahibi iptal edebilir.
        var iptal = await servis.IptalEtAsync(randevuId, pamuk.SahipId);
        Assert.True(iptal.Basarili);
        var kayit = await servis.UyeRandevuGetirAsync(randevuId, pamuk.SahipId);
        Assert.Equal(RandevuDurumu.Iptal, kayit!.Durum);
    }
}
