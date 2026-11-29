using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")] Bekliyor = 0,
    [Display(Name = "Onaylandı")] Onaylandi = 1,
    [Display(Name = "Reddedildi")] Reddedildi = 2,
    [Display(Name = "Tamamlandı")] Tamamlandi = 3,
    [Display(Name = "İptal Edildi")] IptalEdildi = 4
}

// Ekranda Türkçe ad ve Bootstrap rozet rengi göstermek için yardımcı metotlar
public static class RandevuDurumuUzantilari
{
    public static string Ad(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        _ => durum.ToString()
    };

    public static string RozetSinifi(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "bg-warning text-dark",
        RandevuDurumu.Onaylandi => "bg-primary",
        RandevuDurumu.Reddedildi => "bg-danger",
        RandevuDurumu.Tamamlandi => "bg-success",
        _ => "bg-secondary"
    };
}