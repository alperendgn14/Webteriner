using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<UygulamaKullanicisi> _userManager;
    private readonly SignInManager<UygulamaKullanicisi> _signInManager;

    public AuthApiController(
        UserManager<UygulamaKullanicisi> userManager,
        SignInManager<UygulamaKullanicisi> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // POST /api/auth/token
    [HttpPost("token")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> TokenAl([FromBody] TokenIstekDto istek)
    {
        var kullanici = await _userManager.FindByEmailAsync(istek.Email.Trim());
        if (kullanici is null)
            return Unauthorized(new { hata = "E-posta veya şifre hatalı." });

        var sifreDogruMu = await _signInManager.CheckPasswordSignInAsync(
            kullanici, istek.Sifre, lockoutOnFailure: false);

        if (!sifreDogruMu.Succeeded)
            return Unauthorized(new { hata = "E-posta veya şifre hatalı." });

        var principal = await _signInManager.CreateUserPrincipalAsync(kullanici);

        return SignIn(principal, authenticationScheme: IdentityConstants.BearerScheme);
    }
}