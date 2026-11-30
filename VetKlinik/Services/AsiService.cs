using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;

namespace VetKlinik.Services;

public interface IAsiService
{
    // sahipId null ise (admin) sahip filtresi uygulanmaz
    Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string? sahipId);
    Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(string hayvanAdi, string sahipId);
}

public class AsiService(ApplicationDbContext db, IEvcilHayvanService hayvanService) : IAsiService
{
    public async Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string? sahipId)
    {
        var hayvan = await db.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId && (sahipId == null || h.SahipId == sahipId));
        if (hayvan is null) return null;

        var bugun = DateTime.Today;
        var tumAsilar = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiBilgisiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi))
            .ToList();
        var yaklasanAsilar = tumAsilar
            .Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToList();

        return new AsiTakvimiDto(hayvan.Id, hayvan.Ad, tumAsilar, yaklasanAsilar);
    }

    public async Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(string hayvanAdi, string sahipId)
    {
        var hayvan = await hayvanService.AdIleBulAsync(hayvanAdi, sahipId);
        if (hayvan is null) return null;
        return await AsiTakvimiGetirAsync(hayvan.Id, sahipId);
    }
}