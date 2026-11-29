using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Identity'nin hazır kullanıcı sınıfını genişletiyoruz (Email, PasswordHash vb. IdentityUser'dan gelir).
public class ApplicationUser : IdentityUser
{
    public string AdSoyad { get; set; } = string.Empty;

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}