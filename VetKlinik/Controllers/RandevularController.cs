using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Extensions;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevularController(
    ApplicationDbContext db,
    IRandevuService randevuService,
    IEvcilHayvanService hayvanService) : Controller
{
    // Rolüne göre liste: admin hepsini, hekim kendi randevularını, üye kendi hayvanlarınınkini görür
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var kullaniciId = User.KullaniciId();
        IQueryable<Randevu> sorgu = db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet);

        if (User.IsInRole(Roller.Veteriner))
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        else if (!User.IsInRole(Roller.Admin))
            sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);

        if (durum.HasValue) // LINQ ile durum filtresi
            sorgu = sorgu.Where(r => r.Durum == durum.Value);

        ViewBag.Durumlar = new SelectList(
            Enum.GetValues<RandevuDurumu>().Select(d => new { Deger = (int)d, Ad = d.Ad() }),
            "Deger", "Ad", (int?)durum);

        return View(await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync());
    }

    private async Task DropdownlariDoldurAsync()
    {
        var hayvanlar = await hayvanService.SahibinHayvanlariAsync(User.KullaniciId());
        ViewBag.Hayvanlar = new SelectList(hayvanlar, nameof(EvcilHayvan.Id), nameof(EvcilHayvan.Ad));

        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hizmetler = new SelectList(
            hizmetler.Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} TL)" }),
            "Id", "Metin");

        var hekimler = await db.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
        ViewBag.Hekimler = new SelectList(hekimler, nameof(Veteriner.Id), nameof(Veteriner.AdSoyad));
    }

    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        await DropdownlariDoldurAsync();
        return View(new RandevuOlusturViewModel { EvcilHayvanId = evcilHayvanId, Tarih = DateTime.Today.AddDays(1) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(RandevuOlusturViewModel model)
    {
        if (ModelState.IsValid)
        {
            var baslangic = model.Tarih!.Value.Date + model.Saat!.Value.ToTimeSpan();
            var sonuc = await randevuService.RandevuOlusturAsync(
                User.KullaniciId(), model.EvcilHayvanId!.Value, model.HizmetId!.Value, model.VeterinerId!.Value, baslangic);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }
            // Saat uygun değilse sistem kullanıcıyı nedeniyle birlikte uyarır
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await DropdownlariDoldurAsync();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public Task<IActionResult> Onayla(int id) => DurumDegistir(id, RandevuDurumu.Onaylandi);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner + "," + Roller.Admin)]
    public Task<IActionResult> Reddet(int id) => DurumDegistir(id, RandevuDurumu.Reddedildi);

    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum)
    {
        var sonuc = await randevuService.DurumGuncelleAsync(id, yeniDurum, User.KullaniciId(), User.IsInRole(Roller.Admin));
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await randevuService.IptalEtAsync(id, User.KullaniciId());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var kullaniciId = User.KullaniciId();
        var randevu = await db.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id && r.Veteriner!.KullaniciId == kullaniciId);
        if (randevu is null) return NotFound(); // başka hekimin randevusu da 404
        return View(randevu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Veteriner)]
    public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
    {
        var sonuc = await randevuService.MuayeneNotuKaydetAsync(id, muayeneNotu, User.KullaniciId());
        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return sonuc.Basarili
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(MuayeneNotu), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await db.Randevular.FindAsync(id);
        if (randevu is null) return NotFound();

        db.Randevular.Remove(randevu);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }
}