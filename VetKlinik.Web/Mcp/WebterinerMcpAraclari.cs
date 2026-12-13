using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetKlinik.Web.Models.Sabitler;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Mcp;

[McpServerToolType]
public static class WebterinerMcpAraclari
{
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static (string KullaniciId, bool YetkiliRolMu) KullaniciBilgisiniAl(IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;
        var kullaniciId = user?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(kullaniciId))
            throw new UnauthorizedAccessException("Bu MCP aracını kullanmak için geçerli bir erişim token'ı gereklidir.");

        var yetkiliRolMu = user!.IsInRole(Roller.Admin) || user.IsInRole(Roller.Veteriner);
        return (kullaniciId, yetkiliRolMu);
    }

    [McpServerTool(Name = "evcil_hayvanlarim")]
    [Description("Oturum açmış kullanıcının kayıtlı evcil hayvanlarını ID, ad, tür, ırk ve kilo bilgileriyle listeler.")]
    public static async Task<string> EvcilHayvanlarimAsync(
        IEvcilHayvanServisi hayvanServisi,
        IHttpContextAccessor httpContextAccessor)
    {
        var (kullaniciId, yetkiliRolMu) = KullaniciBilgisiniAl(httpContextAccessor);
        var hayvanlar = await hayvanServisi.HayvanlariGetirAsync(kullaniciId, yetkiliRolMu);

        if (!hayvanlar.Any())
        {
            return JsonSerializer.Serialize(new
            {
                mesaj = "Hesabınıza kayıtlı evcil hayvan bulunmamaktadır."
            }, JsonAyarlari);
        }

        var sonuc = hayvanlar.Select(h => new
        {
            h.Id,
            h.Ad,
            h.Tur,
            h.Irk,
            DogumTarihi = h.DogumTarihi.ToString("yyyy-MM-dd"),
            h.Kilo,
            AsiSayisi = h.AsiKayitlari.Count
        });

        return JsonSerializer.Serialize(sonuc, JsonAyarlari);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir tarih ve hizmet ID için o gün boş olan veteriner hekimleri ve uygun saat aralıklarını listeler.")]
    public static async Task<string> UygunSaatlerAsync(
        IRandevuServisi randevuServisi,
        IKlinikYonetimServisi klinikServisi,
        [Description("Hizmetin sayısal ID değeri (örneğin 1: Genel Muayene).")] int hizmetId,
        [Description("Sorgulanacak tarih (YYYY-AA-GG formatında, örneğin 2026-12-16).")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
        {
            return JsonSerializer.Serialize(new
            {
                hata = "Geçersiz tarih formatı. Tarih YYYY-AA-GG biçiminde olmalıdır (örneğin 2026-12-16)."
            }, JsonAyarlari);
        }

        var hizmet = await klinikServisi.HizmetGetirAsync(hizmetId);
        if (hizmet is null)
        {
            var mevcutHizmetler = await klinikServisi.TumHizmetleriGetirAsync();
            return JsonSerializer.Serialize(new
            {
                hata = $"ID={hizmetId} olan hizmet bulunamadı.",
                mevcutHizmetler = mevcutHizmetler.Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
            }, JsonAyarlari);
        }

        var slotlar = await randevuServisi.UygunSaatleriGetirAsync(hizmetId, seciliTarih);

        return JsonSerializer.Serialize(new
        {
            hizmet = new { hizmet.Id, hizmet.Ad, hizmet.SureDakika, hizmet.Ucret },
            tarih = seciliTarih.ToString("yyyy-MM-dd"),
            uygunSlotSayisi = slotlar.Count,
            uygunSaatler = slotlar
        }, JsonAyarlari);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Adı verilen evcil hayvanın geçmiş ve yaklaşan aşı takvimini döner. Yalnızca kullanıcının kendi evcil hayvanları sorgulanabilir.")]
    public static async Task<string> AsiTakvimiAsync(
        IRaporlamaServisi raporlamaServisi,
        IHttpContextAccessor httpContextAccessor,
        [Description("Aşı takvimi sorgulanacak evcil hayvanın adı (örneğin Pamuk).")] string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return JsonSerializer.Serialize(new { hata = "Evcil hayvan adı boş olamaz." }, JsonAyarlari);
        }

        var (kullaniciId, yetkiliRolMu) = KullaniciBilgisiniAl(httpContextAccessor);
        var (bulundu, raporlar) = await raporlamaServisi.AsiTakvimiAdaGoreGetirAsync(
            hayvanAdi, kullaniciId, yetkiliRolMu);

        if (!bulundu)
        {
            return JsonSerializer.Serialize(new
            {
                mesaj = $"Erişim yetkiniz dahilinde '{hayvanAdi}' adına sahip bir evcil hayvan bulunamadı."
            }, JsonAyarlari);
        }

        return JsonSerializer.Serialize(raporlar, JsonAyarlari);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Seçilen evcil hayvan, hizmet, veteriner, tarih ve saat için 'Bekliyor' durumunda yeni randevu oluşturur. Çakışma, mesai dışı saat veya yetki ihlali varsa nedenini açıklar.")]
    public static async Task<string> RandevuOlusturAsync(
        IRandevuServisi randevuServisi,
        IHttpContextAccessor httpContextAccessor,
        [Description("Randevu alınacak evcil hayvanın ID değeri.")] int evcilHayvanId,
        [Description("Alınacak hizmetin ID değeri.")] int hizmetId,
        [Description("Seçilen veteriner hekimin ID değeri.")] int veterinerId,
        [Description("Randevu tarihi (YYYY-AA-GG formatında, örneğin 2026-12-16).")] string tarih,
        [Description("Randevu başlangıç saati (SS:dd formatında, örneğin 14:00).")] string saat)
    {
        if (!DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
            return JsonSerializer.Serialize(new { basarili = false, hata = "Tarih YYYY-AA-GG formatında olmalıdır." }, JsonAyarlari);

        if (!TimeOnly.TryParseExact(saat.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliSaat))
            return JsonSerializer.Serialize(new { basarili = false, hata = "Saat SS:dd formatında olmalıdır (örneğin 14:00)." }, JsonAyarlari);

        var (kullaniciId, yetkiliRolMu) = KullaniciBilgisiniAl(httpContextAccessor);

        var model = new RandevuOlusturViewModel
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            Tarih = seciliTarih,
            Saat = seciliSaat
        };

        var (basarili, yetkisiz, randevuId, hataMesaji) = await randevuServisi.RandevuOlusturAsync(
            model, kullaniciId, yetkiliRolMu);

        if (yetkisiz)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = hataMesaji ?? "Bu evcil hayvan için randevu oluşturma yetkiniz yok."
            }, JsonAyarlari);
        }

        if (!basarili)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                hata = hataMesaji ?? "Randevu oluşturulamadı."
            }, JsonAyarlari);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            randevuId,
            durum = "Bekliyor",
            mesaj = $"Randevu talebiniz #{randevuId} numarasıyla 'Bekliyor' durumunda oluşturuldu."
        }, JsonAyarlari);
    }
}