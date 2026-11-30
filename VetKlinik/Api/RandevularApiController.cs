using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Api;

[ApiController]
[Route("api/randevular")]
[Authorize(Roles = "Uye,Admin", AuthenticationSchemes = ApiKeyAuthenticationHandler.SemaAdi + ",Identity.Application")]
public class RandevularApiController : ControllerBase
{
    private readonly RandevuServisi _randevular;

    public RandevularApiController(RandevuServisi randevular)
    {
        _randevular = randevular;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<RandevuDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<RandevuDto>>> Listele()
    {
        var liste = await _randevular.UyeRandevulariAsync(User.IdAl());
        return Ok(liste.Select(DtoDonustur).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Detay(int id)
    {
        var randevu = await _randevular.UyeRandevuGetirAsync(id, User.IdAl());
        if (randevu == null)
            return NotFound();

        return Ok(DtoDonustur(randevu));
    }

    [HttpPost]
    [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturIstekDto istek)
    {
        var sahipId = User.IdAl();
        var sonuc = await _randevular.OlusturAsync(sahipId, istek.EvcilHayvanId, istek.HizmetId, istek.VeterinerId, istek.Baslangic);
        if (!sonuc.Basarili)
            return BadRequest(new { mesaj = sonuc.Mesaj });

        var kayit = await _randevular.UyeRandevuGetirAsync(sonuc.Id!.Value, sahipId);
        var dto = DtoDonustur(kayit!);
        return CreatedAtAction(nameof(Detay), new { id = dto.Id }, dto);
    }

    private static RandevuDto DtoDonustur(Randevu r) => new()
    {
        Id = r.Id,
        EvcilHayvanId = r.EvcilHayvanId,
        EvcilHayvanAdi = r.EvcilHayvan.Ad,
        HizmetId = r.HizmetId,
        HizmetAdi = r.Hizmet.Ad,
        VeterinerId = r.VeterinerId,
        VeterinerAdi = r.Veteriner.AdSoyad,
        Baslangic = r.Baslangic,
        Bitis = r.Bitis,
        SureDakika = r.SureDakika,
        Ucret = r.Ucret,
        Durum = r.Durum.ToString()
    };
}
