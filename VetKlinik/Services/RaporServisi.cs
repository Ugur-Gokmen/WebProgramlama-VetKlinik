using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public class RaporServisi
{
    private readonly UygulamaDbContext _db;

    public RaporServisi(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<List<HizmetOzetDto>> HizmetOzetiAsync(DateTime? baslangic = null, DateTime? bitis = null)
    {
        var sorgu = _db.Randevular
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.Iptal);

        if (baslangic.HasValue)
            sorgu = sorgu.Where(r => r.Baslangic >= baslangic.Value.Date);

        if (bitis.HasValue)
        {
            var bitisUst = bitis.Value.Date.AddDays(1);
            sorgu = sorgu.Where(r => r.Baslangic < bitisUst);
        }

        // SQLite decimal Sum desteklemediği için satırları projeksiyonla alıp bellekte grupluyoruz.
        var satirlar = await sorgu
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet.Ad, r.Ucret })
            .ToListAsync();

        return satirlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
            .Select(g => new HizmetOzetDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.HizmetAdi,
                RandevuSayisi = g.Count(),
                Ciro = g.Sum(x => x.Ucret)
            })
            .OrderByDescending(x => x.Ciro)
            .ToList();
    }
}
