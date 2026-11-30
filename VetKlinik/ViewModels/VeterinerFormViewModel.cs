using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "En az bir uzmanlık alanı yazın.")]
    [StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string UzmanlikAlanlari { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    // Sadece yeni hekim eklerken kullanılır (hekimin giriş hesabı)
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Giriş E-postası")]
    public string? Email { get; set; }

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    public List<int> SeciliHizmetIdleri { get; set; } = new();

    // Ekrandaki onay kutuları için; formdan gelmez
    public List<Hizmet> TumHizmetler { get; set; } = new();
}