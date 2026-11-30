using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)] // varsayılan: sadece admin
public class HizmetlerController(ApplicationDbContext db) : Controller
{
    [AllowAnonymous] // hizmet listesini herkes görebilir
    public async Task<IActionResult> Index()
    {
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    public IActionResult Create() => View(new Hizmet { SureDakika = 30 });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,SureDakika,Ucret,Aciklama")] Hizmet hizmet)
    {
        if (!ModelState.IsValid) return View(hizmet);

        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Ad,SureDakika,Ucret,Aciklama")] Hizmet form)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();

        if (!ModelState.IsValid)
        {
            form.Id = id;
            return View(form);
        }

        // Veritabanındaki kaydı alıp sadece izin verilen alanları kopyalıyoruz
        hizmet.Ad = form.Ad;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        hizmet.Aciklama = form.Aciklama;
        await db.SaveChangesAsync();

        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null) return NotFound();

        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}