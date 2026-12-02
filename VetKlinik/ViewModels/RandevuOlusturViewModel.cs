using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels;

public class RandevuOlusturViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçin.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Hekim seçin.")]
    [Display(Name = "Veteriner Hekim")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime? Tarih { get; set; }

    [Required(ErrorMessage = "Saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }
}