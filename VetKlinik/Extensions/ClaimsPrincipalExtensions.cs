using System.Security.Claims;

namespace VetKlinik.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static string KullaniciId(this ClaimsPrincipal kullanici) =>
        kullanici.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Giriş yapmış kullanıcı bulunamadı.");
}
