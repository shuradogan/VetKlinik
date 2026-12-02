using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IRaporService
{
    Task<List<HizmetRaporDto>> HizmetCiroRaporuAsync(DateTime? baslangic, DateTime? bitis);
}

public class RaporService(ApplicationDbContext db) : IRaporService
{
    public async Task<List<HizmetRaporDto>> HizmetCiroRaporuAsync(DateTime? baslangic, DateTime? bitis)
    {
        // Sadece onaylanmış ve tamamlanmış randevular ciroya girer
        var sorgu = db.Randevular.Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi);

        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.Date;
            sorgu = sorgu.Where(r => r.Baslangic >= bas);
        }
        if (bitis.HasValue)
        {
            var son = bitis.Value.Date.AddDays(1); // bitiş günü de dahil
            sorgu = sorgu.Where(r => r.Baslangic < son);
        }

        // LINQ GroupBy: hizmet türüne göre sayı ve toplam ücret (veritabanında GROUP BY olarak çalışır)
        var gruplar = await sorgu
            .GroupBy(r => r.HizmetId)
            .Select(g => new { HizmetId = g.Key, Sayi = g.Count(), Ciro = g.Sum(r => r.Ucret) })
            .ToListAsync();

        var hizmetAdlari = await db.Hizmetler.ToDictionaryAsync(h => h.Id, h => h.Ad);

        return gruplar
            .Select(g => new HizmetRaporDto(g.HizmetId, hizmetAdlari.GetValueOrDefault(g.HizmetId, "?"), g.Sayi, g.Ciro))
            .OrderByDescending(x => x.ToplamCiro)
            .ToList();
    }
}