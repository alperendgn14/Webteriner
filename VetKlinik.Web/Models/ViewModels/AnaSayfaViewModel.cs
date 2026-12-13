using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Models.ViewModels;

public class AnaSayfaViewModel
{
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<VeterinerDto> Veterinerler { get; set; } = new();
}