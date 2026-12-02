using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Extensions;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/evcilhayvanlar")]
[Authorize(AuthenticationSchemes = KimlikSemalari.CerezVeyaToken)]
public class EvcilHayvanlarApiController(IAsiService asiService) : ControllerBase
{
    // GET /api/evcilhayvanlar/3/asilar -> geçmiş ve yaklaşan aşılar
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        string? sahipFiltresi = User.IsInRole(Roller.Admin) ? null : User.KullaniciId();
        var takvim = await asiService.AsiTakvimiGetirAsync(id, sahipFiltresi);
        if (takvim is null) return NotFound(new { mesaj = "Evcil hayvan bulunamadı." }); // başkasının hayvanı da 404
        return Ok(takvim);
    }
}