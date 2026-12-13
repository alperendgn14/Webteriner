using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers;

public class HomeController : Controller
{
    private readonly IKlinikYonetimServisi _klinikServisi;
    private readonly IRaporlamaServisi _raporlamaServisi;

    public HomeController(
        IKlinikYonetimServisi klinikServisi,
        IRaporlamaServisi raporlamaServisi)
    {
        _klinikServisi = klinikServisi;
        _raporlamaServisi = raporlamaServisi;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Hizmetler = await _klinikServisi.TumHizmetleriGetirAsync(),
            Veterinerler = await _raporlamaServisi.VeterinerleriFiltreleAsync()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}