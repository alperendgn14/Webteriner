using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Sabitler;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/evcil-hayvanlar")]
public class AsilarApiController : ControllerBase
{
    private readonly IRaporlamaServisi _raporlamaServisi;

    public AsilarApiController(IRaporlamaServisi raporlamaServisi)
    {
        _raporlamaServisi = raporlamaServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool YetkiliRolMu => User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

    // get /api/evcil-hayvanlar/x/asilar
    [HttpGet("{evcilHayvanId:int}/asilar")]
    [ProducesResponseType(typeof(AsiTakvimiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int evcilHayvanId)
    {
        var (bulundu, yetkili, rapor) = await _raporlamaServisi.AsiTakvimiGetirAsync(
            evcilHayvanId, KullaniciId, YetkiliRolMu);

        if (!bulundu)
            return NotFound(new { hata = $"ID={evcilHayvanId} olan evcil hayvan bulunamadı." });

        if (!yetkili)
            return Forbid();

        return Ok(rapor);
    }
}