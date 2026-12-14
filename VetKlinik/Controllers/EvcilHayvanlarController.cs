using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Extensions;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
public class EvcilHayvanlarController(
    ApplicationDbContext db,
    IAsiService asiService,
    IWebHostEnvironment env) : Controller
{
    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const long EnBuyukFotografBoyutu = 2 * 1024 * 1024; // 2 MB

    private bool AdminMi => User.IsInRole(Roller.Admin);

    // GÜVENLİK: üye sadece kendi hayvanlarını, admin hepsini görür.
    // Tüm action'lar bu metodu kullandığı için id değiştirmek işe yaramaz.
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar()
    {
        if (AdminMi) return db.EvcilHayvanlar;
        var kullaniciId = User.KullaniciId();
        return db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
    }

    private void TarihiDogrula(EvcilHayvan hayvan)
    {
        if (hayvan.DogumTarihi > DateTime.Today)
            ModelState.AddModelError(nameof(hayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
    }

    // Fotoğrafı kontrol eder; sorun varsa ModelState'e hata yazar
    private void FotografiDogrula(IFormFile? fotograf)
    {
        if (fotograf is null || fotograf.Length == 0) return;

        var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            ModelState.AddModelError("fotograf", "Sadece jpg, png veya webp yükleyebilirsin.");
        else if (fotograf.Length > EnBuyukFotografBoyutu)
            ModelState.AddModelError("fotograf", "Fotoğraf en fazla 2 MB olabilir.");
    }

    // Fotoğrafı wwwroot/uploads altına rastgele adla kaydeder ve adresini döner
    private async Task<string?> FotografKaydetAsync(IFormFile? fotograf)
    {
        if (fotograf is null || fotograf.Length == 0) return null;

        var klasor = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
        var dosyaAdi = $"{Guid.NewGuid()}{uzanti}"; // kullanıcının dosya adına güvenmiyoruz

        await using var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi));
        await fotograf.CopyToAsync(akis);
        return $"/uploads/{dosyaAdi}";
    }

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await ErisilebilirHayvanlar().Include(h => h.Sahip).OrderBy(h => h.Ad).ToListAsync();
        return View(hayvanlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await ErisilebilirHayvanlar()
            .Include(h => h.Sahip)
            .Include(h => h.Randevular).ThenInclude(r => r.Hizmet)
            .Include(h => h.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound(); // başkasının hayvanıysa da 404

        var takvim = await asiService.AsiTakvimiGetirAsync(id, AdminMi ? null : User.KullaniciId());
        return View(new EvcilHayvanDetayViewModel { Hayvan = hayvan, AsiTakvimi = takvim! });
    }

    [Authorize(Roles = Roller.Uye)]
    public IActionResult Create() => View(new EvcilHayvan { DogumTarihi = DateTime.Today.AddYears(-1) });

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotograf)
    {
        TarihiDogrula(hayvan);
        FotografiDogrula(fotograf);
        if (!ModelState.IsValid) return View(hayvan);

        hayvan.SahipId = User.KullaniciId(); // sahip formdan değil, giriş yapan kullanıcıdan gelir
        hayvan.FotografYolu = await FotografKaydetAsync(fotograf);
        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form, IFormFile? fotograf)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();

        TarihiDogrula(form);
        FotografiDogrula(fotograf);
        if (!ModelState.IsValid)
        {
            form.Id = id;
            form.FotografYolu = hayvan.FotografYolu; // mevcut fotoğraf ekranda görünmeye devam etsin
            return View(form);
        }

        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        hayvan.DogumTarihi = form.DogumTarihi;
        hayvan.Kilo = form.Kilo;

        var yeniFotograf = await FotografKaydetAsync(fotograf);
        if (yeniFotograf is not null)
            hayvan.FotografYolu = yeniFotograf; // yeni fotoğraf seçilmediyse eskisi kalır

        await db.SaveChangesAsync();

        TempData["Basari"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await ErisilebilirHayvanlar().FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null) return NotFound();

        db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları ve randevuları da silinir (cascade)
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
