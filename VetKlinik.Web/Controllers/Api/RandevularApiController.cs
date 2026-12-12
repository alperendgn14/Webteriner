using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Sabitler;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers.Api;


[ApiController]
[Route("api/randevular")]
public class RandevularApiController : ControllerBase
{
    private readonly IRandevuServisi _randevuServisi;
    private readonly IKlinikYonetimServisi _klinikServisi;

    public RandevularApiController(
        IRandevuServisi randevuServisi,
        IKlinikYonetimServisi klinikServisi)
    {
        _randevuServisi = randevuServisi;
        _klinikServisi = klinikServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => User.IsInRole(Roller.Admin);
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);

    // get /api/randevular/uygun-saatler?hizmetId=x&tarih=y
    [HttpGet("uygun-saatler")]
    [ProducesResponseType(typeof(List<UygunSaatDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<UygunSaatDto>>> UygunSaatler(
        [FromQuery] int hizmetId,
        [FromQuery] DateOnly? tarih)
    {
        if (hizmetId <= 0 || !tarih.HasValue)
            return BadRequest(new { hata = "Geçerli bir hizmetId ve tarih (yıl-ay-gün) parametresi zorunludur." });
        if (tarih.Value < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest(new { hata = "Geçmiş bir tarih için uygun saat sorgulayamazsınız." });

        var hizmet = await _klinikServisi.HizmetGetirAsync(hizmetId);
        if (hizmet is null)
            return NotFound(new { hata = $"ID={hizmetId} olan hizmet bulunamadı." });

        var slotlar = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
        return Ok(slotlar);
    }

    // get /api/randevular/x
    [Authorize]
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RandevuDetayDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDetayDto>> Detay(int id)
    {
        var (bulundu, yetkili, randevu) = await _randevuServisi.RandevuGetirAsync(id, KullaniciId, AdminMi, VeterinerMi);
        if (!bulundu)
            return NotFound(new { hata = $"ID = {id} olan randevu bulunamadı." });
        if (!yetkili)
            return Forbid();

        var dto = new RandevuDetayDto
        {
            Id = randevu!.Id,
            EvcilHayvanAdi = randevu.EvcilHayvan.Ad,
            VeterinerAdSoyad = randevu.Veteriner.AdSoyad,
            HizmetAdi = randevu.Hizmet.Ad,
            BaslangicZamani = randevu.BaslangicZamani,
            BitisZamani = randevu.BaslangicZamani.AddMinutes(randevu.SureDakika),
            SureDakika = randevu.SureDakika,
            Ucret = randevu.Ucret,
            Durum = randevu.Durum.ToString(),
            MuayeneNotu = randevu.MuayeneNotu
        };
        return Ok(dto);
    }

    // post /api/randevular
    [Authorize]
    [HttpPost]
    [ProducesResponseType(typeof(RandevuDetayDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<RandevuDetayDto>> Olustur([FromBody] RandevuOlusturIstekDto istek)
    {
        var model = new RandevuOlusturViewModel
        {
            EvcilHayvanId = istek.EvcilHayvanId,
            HizmetId = istek.HizmetId,
            VeterinerId = istek.VeterinerId,
            Tarih = istek.Tarih,
            Saat = istek.Saat
        };

        var (basarili, yetkisiz, randevuId, hata) = await _randevuServisi.RandevuOlusturAsync(
            model, KullaniciId, AdminMi || VeterinerMi);

        if (yetkisiz)
            return Forbid();

        if (!basarili)
            return BadRequest(new { hata });

        var (_, _, randevu) = await _randevuServisi.RandevuGetirAsync(randevuId!.Value, KullaniciId, AdminMi, VeterinerMi);
        var dto = new RandevuDetayDto
        {
            Id = randevu!.Id,
            EvcilHayvanAdi = randevu.EvcilHayvan.Ad,
            VeterinerAdSoyad = randevu.Veteriner.AdSoyad,
            HizmetAdi = randevu.Hizmet.Ad,
            BaslangicZamani = randevu.BaslangicZamani,
            BitisZamani = randevu.BaslangicZamani.AddMinutes(randevu.SureDakika),
            SureDakika = randevu.SureDakika,
            Ucret = randevu.Ucret,
            Durum = randevu.Durum.ToString(),
            MuayeneNotu = randevu.MuayeneNotu
        };

        return CreatedAtAction(nameof(Detay), new { id = dto.Id }, dto);
    }
}
