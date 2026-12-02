using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Services;
using Microsoft.AspNetCore.Authorization;
using VetKlinik.Extensions;
using VetKlinik.Models;

namespace VetKlinik.Controllers.Api;

[ApiController]              // otomatik model doğrulama ve 400 cevapları
[Route("api/randevular")]
public class RandevularApiController(ApplicationDbContext db, IRandevuService randevuService) : ControllerBase
{
    // GET /api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-01&veterinerId=1
    [HttpGet("uygun-saatler")]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunSaatler(
        [FromQuery] int hizmetId, [FromQuery] DateTime tarih, [FromQuery] int? veterinerId)
    {
        if (tarih.Date < DateTime.Today)
            return BadRequest(new { mesaj = "Geçmiş bir tarih için saat sorgulanamaz." });   // 400

        if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
            return NotFound(new { mesaj = $"{hizmetId} numaralı hizmet bulunamadı." });     // 404

        var saatler = await randevuService.UygunSaatleriGetirAsync(hizmetId, tarih, veterinerId);
        return Ok(saatler);                                                                  // 200
    }

        // GET /api/randevular/5  -> üye sadece kendi randevusunu, admin hepsini görür
    [HttpGet("{id:int}")]
    [Authorize(AuthenticationSchemes = KimlikSemalari.CerezVeyaToken)]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var dto = await RandevuDtoGetirAsync(id);
        if (dto is null) return NotFound(new { mesaj = "Randevu bulunamadı." });
        return Ok(dto);
    }

    // POST /api/randevular  -> 201 Created ya da 400 (nedeniyle birlikte)
    [HttpPost]
    [Authorize(AuthenticationSchemes = KimlikSemalari.CerezVeyaToken, Roles = Roller.Uye)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        var sonuc = await randevuService.RandevuOlusturAsync(
            User.KullaniciId(), istek.EvcilHayvanId, istek.HizmetId, istek.VeterinerId, istek.Baslangic);
        if (!sonuc.Basarili) return BadRequest(new { mesaj = sonuc.Mesaj });

        var dto = await RandevuDtoGetirAsync(sonuc.Id!.Value);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Id }, dto); // 201 + Location başlığı
    }

    private async Task<RandevuDto?> RandevuDtoGetirAsync(int id)
    {
        var adminMi = User.IsInRole(Roller.Admin);
        var kullaniciId = User.KullaniciId();
        return await db.Randevular
            .Where(r => r.Id == id && (adminMi || r.EvcilHayvan!.SahipId == kullaniciId))
            .Select(r => new RandevuDto(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad,
                                        r.Baslangic, r.Bitis, r.SureDakika, r.Ucret, r.Durum.ToString()))
            .FirstOrDefaultAsync();
    }
}