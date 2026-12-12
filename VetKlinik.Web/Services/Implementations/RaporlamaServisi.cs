using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Services.Implementations;

public class RaporlamaServisi : IRaporlamaServisi
{
    private readonly ApplicationDbContext _context;

    public RaporlamaServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinerDto>> VeterinerleriFiltreleAsync(
        string? uzmanlik = null, int? klinikId = null, int? hizmetId = null)
    {
        var sorgu = _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .AsNoTracking()
            .AsQueryable();

        if (klinikId.HasValue)
            sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);

        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));

        var liste = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();

        // türkçe küçük büyük harf duyarlılığı
        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim();
            liste = liste
                .Where(v => v.UzmanlikAlani.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
                .ToList();
        }

        return liste.Select(v => new VeterinerDto
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            UzmanlikAlani = v.UzmanlikAlani,
            KlinikAdi = v.Klinik.Ad,
            Hizmetler = v.Hizmetler.Select(h => h.Ad).OrderBy(ad => ad).ToList(),
            MusaitlikOzeti = v.Musaitlikler
                .OrderBy(m => m.HaftaninGunu == DayOfWeek.Sunday ? 7 : (int)m.HaftaninGunu)
                .ThenBy(m => m.BaslangicSaati)
                .Select(m => $"{GunAdi(m.HaftaninGunu)} {m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm}")
                .ToList()
        }).ToList();
    }
    public async Task<(bool Bulundu,bool Yetkili,AsiTakvimiDto?Rapor)> AsiTakvimiGetirAsync(
        int evcilHayvanId, string kullaniciId,bool yetkiliRolMu)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);

        if (hayvan is null)
            return (false, true, null);
        if (!yetkiliRolMu && hayvan.SahipId != kullaniciId)
            return (true, false, null);
        return (true, true, AsiTakvimiDtoOlustur(hayvan));
    }

    public async Task<(bool Bulundu,List<AsiTakvimiDto> Raporlar)> AsiTakvimiAdaGoreGetirAsync(
        string hayvanAdi, string kullaniciId,bool yetkiliRolMu)
    {
        var sorgu = _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .AsNoTracking()
            .AsQueryable();

        //idor koruması
        if (!yetkiliRolMu)
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);

        var aranan = hayvanAdi.Trim();
        var adaylar = await sorgu.ToListAsync();
        var eslesenler = adaylar
            .Where(h => h.Ad.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(h => h.Ad)
            .Select(AsiTakvimiDtoOlustur)
            .ToList();

        return (eslesenler.Any(), eslesenler);
    }

    public async Task<List<HizmetCiroRaporuDto>> HizmetCiroRaporuGetirAsync(
        DateOnly?baslangic = null, DateOnly? bitis = null)
    {
        var sorgu = _context.Randevular
            .Include(r => r.Hizmet)
            .AsNoTracking()
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi);

        if (baslangic.HasValue)
        {
            var baslangicTarihi = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= baslangicTarihi);
        }

        if (bitis.HasValue)
        {
            var bitisTarihi = bitis.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicZamani < bitisTarihi);
        }

        var kayitlar = await sorgu.ToListAsync();
        return kayitlar
            .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })
            .Select(g => new HizmetCiroRaporuDto
            {
                HizmetId = g.Key.HizmetId,
                HizmetAdi = g.Key.Ad,
                ToplamRandevuSayisi = g.Count(),
                TamamlananSayisi = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                ToplamCiro = g.Sum(r => r.Ucret)
            })
            .OrderByDescending(x => x.ToplamCiro)
            .ToList();
    }

    private static AsiTakvimiDto AsiTakvimiDtoOlustur(EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Durum = AsiDurumuBelirle(a.SonrakiDozTarihi, bugun)
            })
            .ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Durum = AsiDurumuBelirle(a.SonrakiDozTarihi, bugun)
            })
            .ToList();

        return new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            GecmisAsilar = gecmis,
            YaklasanAsilar = yaklasan
        };
    }

    private static string AsiDurumuBelirle(DateOnly?sonrakiDoz,DateOnly bugun)
    {
        if (!sonrakiDoz.HasValue) return "Tamamlandı";
        if (sonrakiDoz.Value < bugun) return "Gecikmiş";
        if (sonrakiDoz.Value <= bugun.AddDays(30)) return "Yaklaşıyor";
        return "Güncel";
    }

    private static string GunAdi(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => gun.ToString()
    };

}
