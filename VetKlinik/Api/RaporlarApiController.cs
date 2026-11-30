using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = "Admin", AuthenticationSchemes = ApiKeyAuthenticationHandler.SemaAdi + ",Identity.Application")]
public class RaporlarApiController : ControllerBase
{
    private readonly RaporServisi _raporlar;

    public RaporlarApiController(RaporServisi raporlar)
    {
        _raporlar = raporlar;
    }

    [HttpGet("hizmet-ozeti")]
    [ProducesResponseType(typeof(List<HizmetOzetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<HizmetOzetDto>>> HizmetOzeti([FromQuery] DateTime? baslangic = null, [FromQuery] DateTime? bitis = null)
    {
        if (baslangic.HasValue && bitis.HasValue && baslangic.Value.Date > bitis.Value.Date)
            return BadRequest("Başlangıç tarihi bitiş tarihinden büyük olamaz.");

        return Ok(await _raporlar.HizmetOzetiAsync(baslangic, bitis));
    }
}
