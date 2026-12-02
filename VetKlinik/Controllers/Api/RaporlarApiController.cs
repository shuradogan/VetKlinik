using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(AuthenticationSchemes = KimlikSemalari.CerezVeyaToken, Roles = Roller.Admin)]
public class RaporlarApiController(IRaporService raporService) : ControllerBase
{
    // GET /api/raporlar/hizmetler?baslangic=2026-11-01&bitis=2026-12-31
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporDto>>> Hizmetler([FromQuery] DateTime? baslangic, [FromQuery] DateTime? bitis)
    {
        if (baslangic > bitis)
            return BadRequest(new { mesaj = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });
        return Ok(await raporService.HizmetCiroRaporuAsync(baslangic, bitis));
    }
}