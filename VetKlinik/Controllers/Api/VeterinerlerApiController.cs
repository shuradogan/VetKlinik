using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController(ApplicationDbContext db, IRandevuService randevuService) : ControllerBase
{
    // GET /api/veterinerler             -> tüm hekimler
    // GET /api/veterinerler?hizmetId=3  -> sadece o hizmeti verenler (LINQ filtresi)
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] int? hizmetId)
    {
        var sorgu = db.Veterinerler.AsQueryable();
        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.UzmanlikAlanlari, v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();
        return Ok(liste); // 200
    }

    // GET /api/veterinerler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var hekim = await db.Veterinerler
            .Where(v => v.Id == id)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.UzmanlikAlanlari, v.Hizmetler.Select(h => h.Ad).ToList()))
            .FirstOrDefaultAsync();
        if (hekim is null) return NotFound(new { mesaj = $"{id} numaralı hekim bulunamadı." }); // 404
        return Ok(hekim);
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-01
    // Belirli bir tarihte, seçilen hizmet için boş saati olan hekimler
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunHekimDto>>> UygunHekimler([FromQuery] int hizmetId, [FromQuery] DateTime tarih)
    {
        if (tarih.Date < DateTime.Today)
            return BadRequest(new { mesaj = "Geçmiş bir tarih seçilemez." }); // 400
        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { mesaj = $"{hizmetId} numaralı hizmet bulunamadı." });

        var saatler = await randevuService.UygunSaatleriGetirAsync(hizmetId, tarih);
        var hekimler = saatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
            .Select(g => new UygunHekimDto(g.Key.VeterinerId, g.Key.VeterinerAdi, g.Count(),
                                           g.Min(s => s.Baslangic), g.Max(s => s.Baslangic)))
            .OrderBy(h => h.IlkBosSaat)
            .ToList();
        return Ok(hekimler);
    }
}