using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Sabitler;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Authorize(Roles = Roller.Admin)]
[Route("api/raporlar")]
public class RaporlarApiController : ControllerBase
{
    private readonly IRaporlamaServisi _raporlamaServisi;

    public RaporlarApiController(IRaporlamaServisi raporlamaServisi)
    {
        _raporlamaServisi = raporlamaServisi;
    }

    // get /api/raporlar/hizmet-ciro?baslangic=başlangıçtarihi&bitis=bitiştarihi
    [HttpGet("hizmet-ciro")]
    [ProducesResponseType(typeof(List<HizmetCiroRaporuDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<HizmetCiroRaporuDto>>> HizmetCiroRaporu(
        [FromQuery] DateOnly? baslangic = null,
        [FromQuery] DateOnly? bitis = null)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis.Value < baslangic.Value)
            return BadRequest(new { hata = "Bitiş tarihi başlangıç tarihinden önce olamaz." });

        var rapor = await _raporlamaServisi.HizmetCiroRaporuGetirAsync(baslangic, bitis);
        return Ok(rapor);
    }
}