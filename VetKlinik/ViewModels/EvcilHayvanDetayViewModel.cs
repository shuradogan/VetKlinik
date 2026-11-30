using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.ViewModels;

public class EvcilHayvanDetayViewModel
{
    public EvcilHayvan Hayvan { get; set; } = null!;
    public AsiTakvimiDto AsiTakvimi { get; set; } = null!;
}