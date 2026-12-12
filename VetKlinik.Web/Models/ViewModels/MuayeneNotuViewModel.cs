using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.ViewModels;

public class MuayeneNotuViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Muayene notu boş bırakılamaz.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Muayene notu 5 ile 1000 karakter arasında olmalıdır.")]
    [Display(Name = "Muayene Notu")]
    public string MuayeneNotu { get; set; } = string.Empty;
}