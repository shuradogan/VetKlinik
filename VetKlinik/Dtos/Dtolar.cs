using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos;

// Servis işlemlerinin sonucu: başarılı mı, mesaj, oluşan kaydın Id'si
public record IslemSonucu(bool Basarili, string Mesaj, int? Id = null);

public record UygunSaatDto(int VeterinerId, string VeterinerAdi, DateTime Baslangic, DateTime Bitis);

public record UygunHekimDto(int VeterinerId, string VeterinerAdi, int BosSaatSayisi, DateTime IlkBosSaat, DateTime SonBosSaat);

public record VeterinerDto(int Id, string AdSoyad, string UzmanlikAlanlari, List<string> Hizmetler);

public record AsiBilgisiDto(int Id, string AsiAdi, DateTime YapildigiTarih, DateTime? SonrakiDozTarihi);

public record AsiTakvimiDto(int EvcilHayvanId, string HayvanAdi, List<AsiBilgisiDto> TumAsilar, List<AsiBilgisiDto> YaklasanAsilar);

public record RandevuDto(int Id, string EvcilHayvan, string Hizmet, string Veteriner,
    DateTime Baslangic, DateTime Bitis, int SureDakika, decimal Ucret, string Durum);

public record HizmetRaporDto(int HizmetId, string HizmetAdi, int RandevuSayisi, decimal ToplamCiro);

// API ile randevu oluştururken gelen istek gövdesi
public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçin.")]
    public int EvcilHayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçin.")]
    public int HizmetId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hekim seçin.")]
    public int VeterinerId { get; set; }

    public DateTime Baslangic { get; set; }
}