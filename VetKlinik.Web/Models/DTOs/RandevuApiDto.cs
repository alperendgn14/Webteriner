using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.DTOs;

public class RandevuOlusturIstekDto
{
    [Required(ErrorMessage ="Evcil Hayvan Id Zorunludur.")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage ="Hizmet Id Zorunludur.")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage ="Veteriner Id Zorunludur.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage ="Tarih Zorunludur.(Yıl/Ay/Gün)")]
    public DateOnly Tarih { get; set; }

    [Required(ErrorMessage ="Saat Zorunludur. (Saat:Dakika)")]
    public TimeOnly Saat { get; set; }
}

public class RandevuDetayDto
{
    public int Id { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
    public string? MuayeneNotu { get; set; }
}
