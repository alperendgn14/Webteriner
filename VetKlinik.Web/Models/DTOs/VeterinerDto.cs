namespace VetKlinik.Web.Models.DTOs;
public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string KlinikAdi { get; set; } = string.Empty;
    public List<string> Hizmetler { get; set; } = new();
    public List<string> MusaitlikOzeti { get; set; } = new();
}

