namespace VetKlinik.Web.Models.DTOs;

public class HizmetCiroRaporuDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int ToplamRandevuSayisi { get; set; }
    public int TamamlananSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}
