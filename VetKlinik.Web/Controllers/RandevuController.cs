using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Models.Sabitler;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly IRandevuServisi _randevuServisi;
    private readonly IEvcilHayvanServisi _hayvanServisi;
    private readonly IKlinikYonetimServisi _klinikServisi;
    private readonly IVeterinerServisi _veterinerServisi;

    public RandevuController(
        IRandevuServisi randevuServisi,
        IEvcilHayvanServisi hayvanServisi,
        IKlinikYonetimServisi klinikServisi,
        IVeterinerServisi veterinerServisi)
    {
        _randevuServisi = randevuServisi;
        _hayvanServisi = hayvanServisi;
        _klinikServisi = klinikServisi;
        _veterinerServisi = veterinerServisi;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool AdminMi => User.IsInRole(Roller.Admin);
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);
    private bool YetkiliRolMu => AdminMi || VeterinerMi;

    public async Task<IActionResult> Index(RandevuDurumu? durum = null)
    {
        var randevular = await _randevuServisi.RandevulariGetirAsync(KullaniciId, AdminMi, VeterinerMi, durum);
        ViewBag.SeciliDurum = durum;
        ViewBag.AdminMi = AdminMi;
        ViewBag.VeterinerMi = VeterinerMi;
        return View(randevular);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var (bulundu, yetkili, randevu) = await _randevuServisi.RandevuGetirAsync(id, KullaniciId, AdminMi, VeterinerMi);
        if (!bulundu)
            return NotFound();
        if (!yetkili)
            return Forbid();

        ViewBag.AdminMi = AdminMi;
        ViewBag.VeterinerMi = VeterinerMi;
        ViewBag.KullaniciId = KullaniciId;
        return View(randevu);
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        await FormListeleriniYukleAsync();
        return View(new RandevuOlusturViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(RandevuOlusturViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FormListeleriniYukleAsync(model);
            return View(model);
        }

        var (basarili, yetkisiz, randevuId, hata) = await _randevuServisi.RandevuOlusturAsync(model, KullaniciId, YetkiliRolMu);
        if (yetkisiz)
            return Forbid();

        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Randevu oluşturulamadı.");
            await FormListeleriniYukleAsync(model);
            return View(model);
        }

        TempData["Basari"] = "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu.";
        return RedirectToAction(nameof(Detay), new { id = randevuId });
    }

    // ekle'deki jquerynin seçilen hizmet ve tarih için boş saatleri çektiği yer
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih)
    {
        var slotlar = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
        return Json(slotlar);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var (basarili, yetkisiz, hata) = await _randevuServisi.DurumGuncelleAsync(
            id, RandevuDurumu.Onaylandi, KullaniciId, AdminMi, VeterinerMi);

        if (yetkisiz)
            return Forbid();

        if (!basarili)
            TempData["Hata"] = hata;
        else
            TempData["Basari"] = "Randevu onaylandı.";

        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var (basarili, yetkisiz, hata) = await _randevuServisi.DurumGuncelleAsync(
            id, RandevuDurumu.Reddedildi, KullaniciId, AdminMi, VeterinerMi);

        if (yetkisiz)
            return Forbid();

        if (!basarili)
            TempData["Hata"] = hata;
        else
            TempData["Basari"] = "Randevu reddedildi.";

        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var (basarili, yetkisiz, hata) = await _randevuServisi.DurumGuncelleAsync(
            id, RandevuDurumu.IptalEdildi, KullaniciId, AdminMi, VeterinerMi);

        if (yetkisiz)
            return Forbid();

        if (!basarili)
            TempData["Hata"] = hata;
        else
            TempData["Basari"] = "Randevu iptal edildi.";

        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> MuayeneNotu(int id)
    {
        var (bulundu, yetkili, randevu) = await _randevuServisi.RandevuGetirAsync(id, KullaniciId, AdminMi, VeterinerMi);
        if (!bulundu)
            return NotFound();

        var ilgiliVeterinerMi = VeterinerMi && randevu!.Veteriner.KullaniciId == KullaniciId;
        if (!yetkili || (!AdminMi && !ilgiliVeterinerMi))
            return Forbid();

        ViewBag.Randevu = randevu;
        return View(new MuayeneNotuViewModel
        {
            RandevuId = randevu!.Id,
            MuayeneNotu = randevu.MuayeneNotu ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu(MuayeneNotuViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var (_, _, randevu) = await _randevuServisi.RandevuGetirAsync(model.RandevuId, KullaniciId, AdminMi, VeterinerMi);
            ViewBag.Randevu = randevu;
            return View(model);
        }

        var (basarili, yetkisiz, hata) = await _randevuServisi.MuayeneNotuKaydetAsync(model, KullaniciId, AdminMi, VeterinerMi);
        if (yetkisiz)
            return Forbid();

        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Muayene notu kaydedilemedi.");
            var (_, _, randevu) = await _randevuServisi.RandevuGetirAsync(model.RandevuId, KullaniciId, AdminMi, VeterinerMi);
            ViewBag.Randevu = randevu;
            return View(model);
        }

        TempData["Basari"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
        return RedirectToAction(nameof(Detay), new { id = model.RandevuId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var (basarili, yetkisiz, hata) = await _randevuServisi.RandevuSilAsync(id, KullaniciId, AdminMi);
        if (yetkisiz)
            return Forbid();

        if (!basarili)
            TempData["Hata"] = hata;
        else
            TempData["Basari"] = "Randevu kaydı silindi.";

        return RedirectToAction(nameof(Index));
    }

    private async Task FormListeleriniYukleAsync(RandevuOlusturViewModel? model = null)
    {
        var hayvanlar = await _hayvanServisi.HayvanlariGetirAsync(KullaniciId, YetkiliRolMu);
        var hizmetler = await _klinikServisi.TumHizmetleriGetirAsync();
        var veterinerler = await _veterinerServisi.TumVeterinerleriGetirAsync();

        ViewBag.HayvanVarMi = hayvanlar.Any();
        ViewBag.EvcilHayvanlar = new SelectList(
            hayvanlar.Select(h => new { h.Id, Metin = YetkiliRolMu ? $"{h.Ad} ({h.Sahip.AdSoyad})" : $"{h.Ad} ({h.Tur})" }),
            "Id", "Metin", model?.EvcilHayvanId);

        ViewBag.Hizmetler = new SelectList(
            hizmetler.Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N0} ₺)" }),
            "Id", "Metin", model?.HizmetId);

        ViewBag.Veterinerler = new SelectList(
            veterinerler.Select(v => new { v.Id, Metin = $"{v.AdSoyad} - {v.UzmanlikAlani}" }),
            "Id", "Metin", model?.VeterinerId);
    }
}