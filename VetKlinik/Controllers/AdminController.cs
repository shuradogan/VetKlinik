using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController(
    ApplicationDbContext db,
    IRaporService raporService,
    UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index(DateTime? baslangic, DateTime? bitis)
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);

        var model = new AdminPanelViewModel
        {
            HizmetSayisi = await db.Hizmetler.CountAsync(),
            VeterinerSayisi = await db.Veterinerler.CountAsync(),
            EvcilHayvanSayisi = await db.EvcilHayvanlar.CountAsync(),
            UyeSayisi = (await userManager.GetUsersInRoleAsync(Roller.Uye)).Count,
            BekleyenRandevuSayisi = await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            BugunkuRandevuSayisi = await db.Randevular.CountAsync(r => r.Baslangic >= bugun && r.Baslangic < yarin),
            Baslangic = baslangic,
            Bitis = bitis,
            HizmetRaporu = await raporService.HizmetCiroRaporuAsync(baslangic, bitis) // API ile aynı servis
        };
        return View(model);
    }

    public async Task<IActionResult> KlinikAyarlari()
    {
        var klinik = await db.Klinikler.FirstOrDefaultAsync();
        if (klinik is null) return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikAyarlari([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik form)
    {
        if (form.KapanisSaati <= form.AcilisSaati)
            ModelState.AddModelError(nameof(form.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalı.");
        if (!ModelState.IsValid) return View(form);

        var klinik = await db.Klinikler.FirstOrDefaultAsync();
        if (klinik is null) return NotFound();

        klinik.Ad = form.Ad;
        klinik.Adres = form.Adres;
        klinik.Telefon = form.Telefon;
        klinik.AcilisSaati = form.AcilisSaati;
        klinik.KapanisSaati = form.KapanisSaati;
        await db.SaveChangesAsync();

        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(KlinikAyarlari));
    }
}