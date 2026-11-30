using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    private Task<List<Hizmet>> TumHizmetleriGetir() => db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

    public async Task<IActionResult> Index()
    {
        var hekimler = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(hekimler);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hekim = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim is null) return NotFound();
        return View(hekim);
    }

    public async Task<IActionResult> Create()
        => View(new VeterinerFormViewModel { TumHizmetler = await TumHizmetleriGetir() });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        // E-posta ve şifre sadece eklerken zorunlu olduğu için burada elle kontrol ediyoruz
        if (string.IsNullOrWhiteSpace(model.Email))
            ModelState.AddModelError(nameof(model.Email), "Giriş e-postası zorunludur.");
        if (string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Şifre zorunludur.");

        if (ModelState.IsValid)
        {
            var kullanici = new ApplicationUser
            {
                UserName = model.Email, Email = model.Email,
                AdSoyad = model.AdSoyad, EmailConfirmed = true
            };
            var sonuc = await userManager.CreateAsync(kullanici, model.Sifre!);
            if (sonuc.Succeeded)
            {
                await userManager.AddToRoleAsync(kullanici, Roller.Veteriner);

                var hekim = new Veteriner
                {
                    AdSoyad = model.AdSoyad,
                    UzmanlikAlanlari = model.UzmanlikAlanlari,
                    Telefon = model.Telefon,
                    KullaniciId = kullanici.Id,
                    Hizmetler = await db.Hizmetler.Where(h => model.SeciliHizmetIdleri.Contains(h.Id)).ToListAsync()
                };
                db.Veterinerler.Add(hekim);
                await db.SaveChangesAsync();

                TempData["Basari"] = "Hekim eklendi. Şimdi çalışma saatlerini tanımla.";
                return RedirectToAction(nameof(Detay), new { id = hekim.Id });
            }
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
        }

        model.TumHizmetler = await TumHizmetleriGetir();
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hekim = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (hekim is null) return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = hekim.Id,
            AdSoyad = hekim.AdSoyad,
            UzmanlikAlanlari = hekim.UzmanlikAlanlari,
            Telefon = hekim.Telefon,
            Email = hekim.Kullanici?.Email,
            SeciliHizmetIdleri = hekim.Hizmetler.Select(h => h.Id).ToList(),
            TumHizmetler = await TumHizmetleriGetir()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        var hekim = await db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (hekim is null) return NotFound();

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.TumHizmetler = await TumHizmetleriGetir();
            return View(model);
        }

        hekim.AdSoyad = model.AdSoyad;
        hekim.UzmanlikAlanlari = model.UzmanlikAlanlari;
        hekim.Telefon = model.Telefon;

        // Hizmetleri güncelle: seçimden çıkarılanları sil, yeni seçilenleri ekle
        var secili = model.SeciliHizmetIdleri;
        foreach (var h in hekim.Hizmetler.Where(x => !secili.Contains(x.Id)).ToList())
            hekim.Hizmetler.Remove(h);

        var eklenecekIdler = secili.Except(hekim.Hizmetler.Select(x => x.Id)).ToList();
        foreach (var h in await db.Hizmetler.Where(x => eklenecekIdler.Contains(x.Id)).ToListAsync())
            hekim.Hizmetler.Add(h);

        await db.SaveChangesAsync();
        TempData["Basari"] = "Hekim bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var hekim = await db.Veterinerler.FindAsync(id);
        if (hekim is null) return NotFound();

        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Bu hekime ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var kullaniciId = hekim.KullaniciId;
        db.Veterinerler.Remove(hekim); // müsaitlik satırları da silinir (cascade)
        await db.SaveChangesAsync();

        // Hekimin giriş hesabını da kaldır
        if (kullaniciId is not null && await userManager.FindByIdAsync(kullaniciId) is { } kullanici)
            await userManager.DeleteAsync(kullanici);

        TempData["Basari"] = "Hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        if (!await db.Veterinerler.AnyAsync(v => v.Id == veterinerId)) return NotFound();

        if (bitis <= baslangic)
        {
            TempData["Hata"] = "Bitiş saati başlangıçtan sonra olmalı.";
            return RedirectToAction(nameof(Detay), new { id = veterinerId });
        }

        // Aynı gün içinde çakışan iki aralık olmasın
        var oGunkuler = await db.Musaitlikler.Where(m => m.VeterinerId == veterinerId && m.Gun == gun).ToListAsync();
        if (oGunkuler.Any(m => baslangic < m.BitisSaati && m.BaslangicSaati < bitis))
        {
            TempData["Hata"] = "Bu aralık aynı gündeki başka bir aralıkla çakışıyor.";
            return RedirectToAction(nameof(Detay), new { id = veterinerId });
        }

        db.Musaitlikler.Add(new Musaitlik { VeterinerId = veterinerId, Gun = gun, BaslangicSaati = baslangic, BitisSaati = bitis });
        await db.SaveChangesAsync();
        TempData["Basari"] = "Çalışma saati eklendi.";
        return RedirectToAction(nameof(Detay), new { id = veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id)
    {
        var musaitlik = await db.Musaitlikler.FindAsync(id);
        if (musaitlik is null) return NotFound();

        db.Musaitlikler.Remove(musaitlik);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Detay), new { id = musaitlik.VeterinerId });
    }
}