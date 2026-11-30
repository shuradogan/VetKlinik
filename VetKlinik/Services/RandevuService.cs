using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IRandevuService
{
    Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null);
    Task<IslemSonucu> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic);
    Task<IslemSonucu> DurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum, string kullaniciId, bool adminMi);
    Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, string muayeneNotu, string veterinerKullaniciId);
    Task<IslemSonucu> IptalEtAsync(int randevuId, string sahipId);
}

public class RandevuService(ApplicationDbContext db) : IRandevuService
{
    private const int SlotAraligiDakika = 15;

    // Çakışma hesabına giren durumlar. Reddedilen ve iptal edilen randevular saati boşaltır.
    private static readonly List<RandevuDurumu> AktifDurumlar =
        [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi];

    private async Task<Klinik> KlinikGetirAsync() =>
        await db.Klinikler.AsNoTracking().FirstOrDefaultAsync() ?? new Klinik();

    public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? veterinerId = null)
    {
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null) return [];

        var klinik = await KlinikGetirAsync();
        var gun = tarih.Date;
        var ertesiGun = gun.AddDays(1);

        // Bu hizmeti verebilen hekimler (istenirse tek bir hekim)
        var hekimler = await db.Veterinerler
            .Include(v => v.Musaitlikler)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .AsNoTracking()
            .ToListAsync();
        var hekimIdleri = hekimler.Select(v => v.Id).ToList();

        // O gün bu hekimlerin aktif randevuları
        var randevular = await db.Randevular
            .Where(r => hekimIdleri.Contains(r.VeterinerId)
                        && AktifDurumlar.Contains(r.Durum)
                        && r.Baslangic < ertesiGun && r.Bitis > gun)
            .AsNoTracking()
            .ToListAsync();

        var sonuc = new List<UygunSaatDto>();
        foreach (var hekim in hekimler)
        {
            foreach (var m in hekim.Musaitlikler.Where(x => x.Gun == gun.DayOfWeek))
            {
                // Hekimin müsaitliği ile klinik saatlerinin kesişimi
                var bas = m.BaslangicSaati > klinik.AcilisSaati ? m.BaslangicSaati : klinik.AcilisSaati;
                var bit = m.BitisSaati < klinik.KapanisSaati ? m.BitisSaati : klinik.KapanisSaati;
                var aralikBitis = gun + bit.ToTimeSpan();

                for (var slot = gun + bas.ToTimeSpan();
                     slot.AddMinutes(hizmet.SureDakika) <= aralikBitis;
                     slot = slot.AddMinutes(SlotAraligiDakika))
                {
                    if (slot <= DateTime.Now) continue; // geçmiş saatler

                    var slotBitis = slot.AddMinutes(hizmet.SureDakika); // hizmet süresi dahil
                    // İki aralık [a1,a2) ve [b1,b2) çakışır: a1 < b2 ve b1 < a2
                    bool dolu = randevular.Any(r => r.VeterinerId == hekim.Id
                                                    && slot < r.Bitis && r.Baslangic < slotBitis);
                    if (!dolu)
                        sonuc.Add(new UygunSaatDto(hekim.Id, hekim.AdSoyad, slot, slotBitis));
                }
            }
        }

        return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAdi).ToList();
    }

    public async Task<IslemSonucu> RandevuOlusturAsync(string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
    {
        // 1) Hayvan bu kullanıcıya mı ait?
        var hayvan = await db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == evcilHayvanId && h.SahipId == sahipId);
        if (hayvan is null) return new(false, "Evcil hayvan bulunamadı veya size ait değil.");

        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null) return new(false, "Hizmet bulunamadı.");

        var hekim = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hekim is null) return new(false, "Veteriner bulunamadı.");

        // 2) Hekim bu hizmeti veriyor mu?
        if (!hekim.Hizmetler.Any(h => h.Id == hizmetId))
            return new(false, $"{hekim.AdSoyad} '{hizmet.Ad}' hizmetini vermiyor. Başka bir hekim seçin.");

        // 3) Zaman kontrolleri
        if (baslangic <= DateTime.Now)
            return new(false, "Geçmiş bir saate randevu alınamaz.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika); // hizmet süresi çakışma hesabına giriyor
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);

        var klinik = await KlinikGetirAsync();
        if (bitis.Date != baslangic.Date || basSaat < klinik.AcilisSaati || bitSaat > klinik.KapanisSaati)
            return new(false, $"Randevu klinik çalışma saatleri ({klinik.AcilisSaati:HH:mm}-{klinik.KapanisSaati:HH:mm}) içinde olmalı. Bu hizmet {hizmet.SureDakika} dakika sürüyor.");

        // 4) Hekim o gün o saatlerde çalışıyor mu?
        bool calisiyor = hekim.Musaitlikler.Any(m =>
            m.Gun == baslangic.DayOfWeek && m.BaslangicSaati <= basSaat && bitSaat <= m.BitisSaati);
        if (!calisiyor)
            return new(false, $"{hekim.AdSoyad} {baslangic:dddd} günü {basSaat:HH:mm}-{bitSaat:HH:mm} arasında çalışmıyor.");

        // 5) Hekimin başka bir randevusuyla çakışıyor mu?
        var cakisan = await db.Randevular
            .Where(r => r.VeterinerId == veterinerId && AktifDurumlar.Contains(r.Durum)
                        && baslangic < r.Bitis && r.Baslangic < bitis)
            .OrderBy(r => r.Baslangic)
            .FirstOrDefaultAsync();
        if (cakisan is not null)
            return new(false, $"Bu saat dolu: {hekim.AdSoyad} hekimin {cakisan.Baslangic:HH:mm}-{cakisan.Bitis:HH:mm} arasında başka bir randevusu var.");

        // 6) Aynı hayvanın aynı saatte başka randevusu olmasın
        bool hayvanMesgul = await db.Randevular.AnyAsync(r => r.EvcilHayvanId == evcilHayvanId
            && AktifDurumlar.Contains(r.Durum) && baslangic < r.Bitis && r.Baslangic < bitis);
        if (hayvanMesgul)
            return new(false, $"{hayvan.Ad} için bu saatlerde zaten bir randevu var.");

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Baslangic = baslangic,
            Bitis = bitis,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor // onay mekanizması: her randevu beklemede başlar
        };
        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();

        return new(true, $"{hayvan.Ad} için {baslangic:dd.MM.yyyy HH:mm} tarihinde {hekim.AdSoyad} ile '{hizmet.Ad}' randevusu oluşturuldu. Durum: Bekliyor.", randevu.Id);
    }

    public async Task<IslemSonucu> DurumGuncelleAsync(int randevuId, RandevuDurumu yeniDurum, string kullaniciId, bool adminMi)
    {
        var randevu = await db.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null) return new(false, "Randevu bulunamadı.");

        // Admin her randevuyu, hekim sadece kendi randevusunu onaylayabilir/reddedebilir
        if (!adminMi && randevu.Veteriner?.KullaniciId != kullaniciId)
            return new(false, "Bu randevu üzerinde yetkiniz yok.");

        // Sadece Bekliyor -> Onaylandı veya Bekliyor -> Reddedildi geçişine izin var
        if (randevu.Durum != RandevuDurumu.Bekliyor
            || yeniDurum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi))
            return new(false, $"'{randevu.Durum.Ad()}' durumundaki randevu '{yeniDurum.Ad()}' yapılamaz.");

        randevu.Durum = yeniDurum;
        await db.SaveChangesAsync();
        return new(true, $"Randevu {yeniDurum.Ad().ToLower()}.");
    }

    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(int randevuId, string muayeneNotu, string veterinerKullaniciId)
    {
        if (string.IsNullOrWhiteSpace(muayeneNotu))
            return new(false, "Muayene notu boş olamaz.");
        if (muayeneNotu.Length > 2000)
            return new(false, "Muayene notu en fazla 2000 karakter olabilir.");

        var randevu = await db.Randevular.Include(r => r.Veteriner).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu is null || randevu.Veteriner?.KullaniciId != veterinerKullaniciId)
            return new(false, "Randevu bulunamadı veya size ait değil.");

        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return new(false, "Muayene notu yalnızca onaylanmış veya tamamlanmış randevuya girilebilir.");

        randevu.MuayeneNotu = muayeneNotu.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await db.SaveChangesAsync();
        return new(true, "Muayene notu kaydedildi, randevu tamamlandı.");
    }

    public async Task<IslemSonucu> IptalEtAsync(int randevuId, string sahipId)
    {
        var randevu = await db.Randevular.Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId && r.EvcilHayvan!.SahipId == sahipId);
        if (randevu is null) return new(false, "Randevu bulunamadı.");

        if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
            return new(false, "Bu randevu iptal edilemez.");
        if (randevu.Baslangic <= DateTime.Now)
            return new(false, "Geçmiş randevular iptal edilemez.");

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return new(true, "Randevu iptal edildi.");
    }
}