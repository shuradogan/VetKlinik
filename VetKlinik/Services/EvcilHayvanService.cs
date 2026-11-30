using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IEvcilHayvanService
{
    Task<List<EvcilHayvan>> SahibinHayvanlariAsync(string sahipId);
    Task<EvcilHayvan?> AdIleBulAsync(string hayvanAdi, string sahipId);
}

public class EvcilHayvanService(ApplicationDbContext db) : IEvcilHayvanService
{
    public Task<List<EvcilHayvan>> SahibinHayvanlariAsync(string sahipId) =>
        db.EvcilHayvanlar.Where(h => h.SahipId == sahipId).OrderBy(h => h.Ad).AsNoTracking().ToListAsync();

    public async Task<EvcilHayvan?> AdIleBulAsync(string hayvanAdi, string sahipId)
    {
        // SQLite'ın lower() fonksiyonu Türkçe harfleri tanımadığı için karşılaştırmayı bellekte yapıyoruz.
        // Sadece bu kullanıcının hayvanları aranır: başkasının "Pamuk"u asla bulunmaz.
        var hayvanlar = await SahibinHayvanlariAsync(sahipId);
        return hayvanlar.FirstOrDefault(h =>
            string.Equals(h.Ad.Trim(), hayvanAdi.Trim(), StringComparison.CurrentCultureIgnoreCase));
    }
}