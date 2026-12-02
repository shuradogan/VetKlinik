using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Extensions;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
public class AsiKayitlariController(ApplicationDbContext db) : Controller
{
    // GÜVENLİK: admin her hayvana, üye sadece kendi hayvanına aşı ekleyebilir
    private async Task<bool> HayvanaErisimVarMi(int hayvanId)
    {
        if (User.IsInRole(Roller.Admin))
            return await db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId);
        var kullaniciId = User.KullaniciId();
        return await db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == kullaniciId);
    }

    private void TarihleriDogrula(AsiKaydi asi)
    {
        if (asi.YapildigiTarih > DateTime.Today)
            ModelState.AddModelError(nameof(asi.YapildigiTarih), "Yapıldığı tarih gelecekte olamaz.");
        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
            ModelState.AddModelError(nameof(asi.SonrakiDozTarihi), "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
    }

    public async Task<IActionResult> Create(int evcilHayvanId)
    {
        if (!await HayvanaErisimVarMi(evcilHayvanId)) return NotFound();
        return View(new AsiKaydi { EvcilHayvanId = evcilHayvanId, YapildigiTarih = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi asi)
    {
        if (!await HayvanaErisimVarMi(asi.EvcilHayvanId)) return NotFound();

        TarihleriDogrula(asi);
        if (!ModelState.IsValid) return View(asi);

        db.AsiKayitlari.Add(asi);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var asi = await db.AsiKayitlari.FindAsync(id);
        if (asi is null || !await HayvanaErisimVarMi(asi.EvcilHayvanId)) return NotFound();
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        var asi = await db.AsiKayitlari.FindAsync(id);
        if (asi is null || !await HayvanaErisimVarMi(asi.EvcilHayvanId)) return NotFound();

        form.Id = id;
        form.EvcilHayvanId = asi.EvcilHayvanId; // hangi hayvana ait olduğu değiştirilemez
        TarihleriDogrula(form);
        if (!ModelState.IsValid) return View(form);

        asi.AsiAdi = form.AsiAdi;
        asi.YapildigiTarih = form.YapildigiTarih;
        asi.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await db.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await db.AsiKayitlari.FindAsync(id);
        if (asi is null || !await HayvanaErisimVarMi(asi.EvcilHayvanId)) return NotFound();

        db.AsiKayitlari.Remove(asi);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = asi.EvcilHayvanId });
    }
}