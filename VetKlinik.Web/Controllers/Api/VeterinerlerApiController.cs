using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly IRaporlamaServisi _raporlamaServisi;

    public VeterinerlerApiController(IRaporlamaServisi raporlamaServisi)
    {
        _raporlamaServisi = raporlamaServisi;
    }

    // GET /api/veterinerler?uzmanlik=Cerrahi&klinikId=1&hizmetId=1
    [HttpGet]
    [ProducesResponseType(typeof(List<VeterinerDto>),StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(
        [FromQuery] string? uzmanlik = null,
        [FromQuery] int? klinikId=null,
        [FromQuery] int? hizmetId = null)
    {
        var sonuc = await _raporlamaServisi.VeterinerleriFiltreleAsync(uzmanlik, klinikId, hizmetId);
        return Ok(sonuc);
    }
}
