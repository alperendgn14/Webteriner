using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Models.ViewModels;

namespace VetKlinik.Web.Services.Interfaces;

public interface IRandevuServisi
{
    Task<List<Randevu>> RandevulariGetirAsync(string kullaniciId, bool adminMi, bool veterinerMi, RandevuDurumu? durumFiltresi = null);
    Task<(bool Bulundu, bool Yetkili, Randevu? Kayit)> RandevuGetirAsync(int id, string kullaniciId, bool adminMi, bool veterinerMi);

    Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);

    Task<(bool Basarili, bool Yetkisiz, int? RandevuId, string? HataMesaji)> RandevuOlusturAsync(
        RandevuOlusturViewModel model, string kullaniciId, bool yetkiliRolMu);

    Task<(bool Basarili, bool Yetkisiz, string? HataMesaji)> DurumGuncelleAsync(
        int randevuId, RandevuDurumu yeniDurum, string kullaniciId, bool adminMi, bool veterinerMi);

    Task<(bool Basarili, bool Yetkisiz, string? HataMesaji)> MuayeneNotuKaydetAsync(
        MuayeneNotuViewModel model, string kullaniciId, bool adminMi, bool veterinerMi);

    Task<(bool Basarili, bool Yetkisiz, string? HataMesaji)> RandevuSilAsync(
        int randevuId, string kullaniciId, bool adminMi);
}