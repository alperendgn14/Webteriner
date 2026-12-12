using VetKlinik.Web.Models.DTOs;

namespace VetKlinik.Web.Services.Interfaces;

public interface IRaporlamaServisi
{
    Task<List<VeterinerDto>> VeterinerleriFiltreleAsync(string? uzmanlik = null, int? klinikId = null, int? hizmetId = null);

    Task<(bool Bulundu, bool Yetkili, AsiTakvimiDto? Rapor)> AsiTakvimiGetirAsync(
        int evcilHayvanId, string kullaniciId, bool yetkiliRolMu);

    Task<(bool Bulundu, List<AsiTakvimiDto> Raporlar)> AsiTakvimiAdaGoreGetirAsync(
        string hayvanAdi, string kullaniciId, bool yetkiliRolMu);

    Task<List<HizmetCiroRaporuDto>> HizmetCiroRaporuGetirAsync(DateOnly? baslangic = null, DateOnly? bitis = null);
}
