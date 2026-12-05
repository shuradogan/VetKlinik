using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Extensions;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// Bu sınıftaki [McpServerTool] metotları MCP aracı olarak yayınlanır.
// ClaimsPrincipal parametresini SDK doldurur: token'ı gönderen kullanıcı.
// Servis parametreleri (IRandevuService vb.) Dependency Injection ile gelir; asistan bunları görmez.
[McpServerToolType]
public static class KlinikAraclari
{
    [McpServerTool(Name = "hizmetler_listesi")]
    [Description("Klinikte verilen hizmetleri numarası, süresi ve ücretiyle listeler. Randevu için hizmet numarası buradan alınır.")]
    public static async Task<string> HizmetlerListesi(ApplicationDbContext db)
    {
        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        var sb = new StringBuilder("Klinik hizmetleri:\n");
        foreach (var h in hizmetler)
            sb.AppendLine($"- [{h.Id}] {h.Ad}: {h.SureDakika} dk, {h.Ucret:N2} TL");
        return sb.ToString();
    }

    [McpServerTool(Name = "hayvanlarim")]
    [Description("Giriş yapmış kullanıcının kayıtlı evcil hayvanlarını listeler.")]
    public static async Task<string> Hayvanlarim(ClaimsPrincipal? user, IEvcilHayvanService hayvanService)
    {
        if (user?.Identity?.IsAuthenticated != true) return "Yetkisiz erişim.";

        var hayvanlar = await hayvanService.SahibinHayvanlariAsync(user.KullaniciId());
        if (hayvanlar.Count == 0) return "Kayıtlı evcil hayvanınız yok.";

        var sb = new StringBuilder("Evcil hayvanlarınız:\n");
        foreach (var h in hayvanlar)
            sb.AppendLine($"- {h.Ad} ({h.Tur}, {h.Kilo} kg, doğum: {h.DogumTarihi:dd.MM.yyyy})");
        return sb.ToString();
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet için verilen tarihte boş olan veteriner hekimleri ve saatleri listeler.")]
    public static async Task<string> UygunSaatler(
        IRandevuService randevuService,
        [Description("Hizmet numarası (hizmetler_listesi aracından alınır)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-01")] string tarih)
    {
        if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Tarih yyyy-MM-dd biçiminde olmalı. Örnek: 2026-12-01";

        var saatler = await randevuService.UygunSaatleriGetirAsync(hizmetId, gun);
        if (saatler.Count == 0)
            return $"{gun:dd.MM.yyyy} tarihinde bu hizmet için boş saat bulunamadı.";

        var sb = new StringBuilder($"{gun:dd MMMM yyyy dddd} için boş saatler:\n");
        foreach (var grup in saatler.GroupBy(s => new { s.VeterinerId, s.VeterinerAdi }))
        {
            var liste = string.Join(", ", grup.Select(s => s.Baslangic.ToString("HH:mm")));
            sb.AppendLine($"- {grup.Key.VeterinerAdi} (veterinerId: {grup.Key.VeterinerId}): {liste}");
        }
        return sb.ToString();
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner. Örnek soru: Pamuk'un bir sonraki aşısı ne zaman?")]
    public static async Task<string> AsiTakvimi(
        ClaimsPrincipal? user,
        IAsiService asiService,
        [Description("Evcil hayvanın adı, örneğin Pamuk")] string hayvanAdi)
    {
        if (user?.Identity?.IsAuthenticated != true) return "Yetkisiz erişim.";

        // Sadece bu kullanıcının hayvanları aranır; başkasının Pamuk'u bulunmaz
        var takvim = await asiService.AsiTakvimiGetirAsync(hayvanAdi, user.KullaniciId());
        if (takvim is null) return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

        var sb = new StringBuilder($"{takvim.HayvanAdi} için aşı takvimi\n\nYaklaşan aşılar:\n");
        if (takvim.YaklasanAsilar.Count == 0) sb.AppendLine("- Yaklaşan aşı yok.");
        foreach (var a in takvim.YaklasanAsilar)
        {
            var kalanGun = (a.SonrakiDozTarihi!.Value - DateTime.Today).Days;
            sb.AppendLine($"- {a.AsiAdi}: {a.SonrakiDozTarihi.Value:dd.MM.yyyy} ({kalanGun} gün sonra)");
        }

        sb.AppendLine("\nYapılmış aşılar:");
        if (takvim.TumAsilar.Count == 0) sb.AppendLine("- Kayıt yok.");
        foreach (var a in takvim.TumAsilar)
            sb.AppendLine($"- {a.AsiAdi}: {a.YapildigiTarih:dd.MM.yyyy}");
        return sb.ToString();
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Evcil hayvan için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse nedenini açıklar.")]
    public static async Task<string> RandevuOlustur(
        ClaimsPrincipal? user,
        IEvcilHayvanService hayvanService,
        IRandevuService randevuService,
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Veteriner numarası (uygun_saatler aracından alınır)")] int veterinerId,
        [Description("Randevu başlangıcı, yyyy-MM-dd HH:mm biçiminde. Örnek: 2026-12-01 10:30")] string tarihSaat)
    {
        if (user?.Identity?.IsAuthenticated != true) return "Yetkisiz erişim.";

        if (!DateTime.TryParseExact(tarihSaat, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            return "tarihSaat yyyy-MM-dd HH:mm biçiminde olmalı. Örnek: 2026-12-01 10:30";

        var kullaniciId = user.KullaniciId();
        var hayvan = await hayvanService.AdIleBulAsync(hayvanAdi, kullaniciId);
        if (hayvan is null) return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı.";

        // MVC sayfası ve REST API ile AYNI servis metodu: çakışma kuralları tek yerde
        var sonuc = await randevuService.RandevuOlusturAsync(kullaniciId, hayvan.Id, hizmetId, veterinerId, baslangic);
        return sonuc.Basarili
            ? $"Başarılı: {sonuc.Mesaj} (Randevu no: {sonuc.Id})"
            : $"Randevu oluşturulamadı: {sonuc.Mesaj}";
    }
}