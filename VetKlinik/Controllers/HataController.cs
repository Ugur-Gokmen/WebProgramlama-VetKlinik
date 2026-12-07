using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Controllers;

[ApiExplorerSettings(IgnoreApi = true)]
public class HataController : Controller
{
    [Route("Hata/Kod")]
    public IActionResult Kod(int kod)
    {
        Response.StatusCode = kod;
        ViewBag.Kod = kod;
        ViewBag.Mesaj = kod switch
        {
            404 => "Aradığınız sayfa veya kayıt bulunamadı.",
            403 => "Bu işlem için yetkiniz yok.",
            401 => "Bu sayfa için giriş yapmalısınız.",
            _ => "Beklenmeyen bir hata oluştu."
        };
        return View("Index");
    }

    public IActionResult Sunucu()
    {
        Response.StatusCode = StatusCodes.Status500InternalServerError;
        var ozellik = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (ozellik?.Path is string yol &&
            (yol.StartsWith("/api", StringComparison.OrdinalIgnoreCase) ||
             yol.StartsWith("/mcp", StringComparison.OrdinalIgnoreCase)))
        {
            return Problem(title: "Sunucu hatası oluştu.", statusCode: StatusCodes.Status500InternalServerError);
        }

        ViewBag.Kod = 500;
        ViewBag.Mesaj = "Sunucu hatası oluştu. Lütfen daha sonra tekrar deneyiniz.";
        return View("Index");
    }
}
