using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Api;

[ApiController]
[Route("api/veterinerler")]
[Authorize(AuthenticationSchemes = ApiKeyAuthenticationHandler.SemaAdi + ",Identity.Application")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly VeterinerServisi _veterinerler;
    private readonly RandevuServisi _randevular;

    public VeterinerlerApiController(VeterinerServisi veterinerler, RandevuServisi randevular)
    {
        _veterinerler = veterinerler;
        _randevular = randevular;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<VeterinerDto>>> TumunuGetir([FromQuery] string? uzmanlik = null, [FromQuery] int? hizmetId = null)
    {
        var liste = await _veterinerler.ListeleAsync();

        var sorgu = liste.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Uzmanlik.Ad.Contains(uzmanlik.Trim(), StringComparison.OrdinalIgnoreCase)));

        if (hizmetId.HasValue && hizmetId.Value > 0)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.HizmetId == hizmetId.Value));

        return Ok(sorgu.Select(v => new VeterinerDto
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            KlinikAdi = v.Klinik.Ad,
            Uzmanliklar = v.Uzmanliklar.Select(u => u.Uzmanlik.Ad).ToList(),
            Hizmetler = v.Hizmetler.Select(h => h.Hizmet.Ad).ToList()
        }).ToList());
    }

    [HttpGet("uygun")]
    [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<VeterinerDto>>> UygunGetir([FromQuery] int hizmetId, [FromQuery] DateTime? tarih)
    {
        if (hizmetId <= 0 || !tarih.HasValue)
            return BadRequest("hizmetId ve tarih zorunludur.");

        var hekimler = await _randevular.UygunHekimleriGetirAsync(hizmetId, tarih.Value);
        return Ok(hekimler.Select(v => new VeterinerDto
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            KlinikAdi = v.Klinik?.Ad ?? "",
            Uzmanliklar = v.Uzmanliklar.Select(u => u.Uzmanlik.Ad).ToList(),
            Hizmetler = v.Hizmetler.Select(h => h.Hizmet.Ad).ToList()
        }).ToList());
    }
}
