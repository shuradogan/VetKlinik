using VetKlinik.Dtos;

namespace VetKlinik.ViewModels;

public class AdminPanelViewModel
{
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int BugunkuRandevuSayisi { get; set; }

    public DateTime? Baslangic { get; set; }
    public DateTime? Bitis { get; set; }
    public List<HizmetRaporDto> HizmetRaporu { get; set; } = new();
}