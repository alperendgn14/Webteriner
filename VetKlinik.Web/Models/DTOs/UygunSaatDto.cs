namespace VetKlinik.Web.Models.DTOs;

public class UygunSaatDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string BaslangicSaati { get; set; } = string.Empty; 
    public string BitisSaati { get; set; } = string.Empty;     
}