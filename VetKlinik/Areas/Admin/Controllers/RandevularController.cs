using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class RandevularController : Controller
{
    private readonly RandevuServisi _randevular;
    private readonly RaporServisi _raporlar;

    public RandevularController(RandevuServisi randevular, RaporServisi raporlar)
    {
        _randevular = randevular;
        _raporlar = raporlar;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Ozet = await _raporlar.HizmetOzetiAsync();
        return View(await _randevular.VeterinerRandevulariAsync(User.IdAl(), true));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await _randevular.DurumDegistirAsync(id, User.IdAl(), true, RandevuDurumu.Onaylandi);
        if (!sonuc.Basarili && sonuc.Mesaj.Contains("bulunamadı"))
            return NotFound();
        TempData["Mesaj"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var sonuc = await _randevular.DurumDegistirAsync(id, User.IdAl(), true, RandevuDurumu.Reddedildi);
        if (!sonuc.Basarili && sonuc.Mesaj.Contains("bulunamadı"))
            return NotFound();
        TempData["Mesaj"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }
}
