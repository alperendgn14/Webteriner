using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.DTOs;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Models.Enums;
using VetKlinik.Web.Models.ViewModels;
using VetKlinik.Web.Services.Interfaces;

namespace VetKlinik.Web.Services.Implementations;

public class RandevuServisi : IRandevuServisi
{
    private readonly ApplicationDbContext _context;

    public RandevuServisi(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Randevu>> RandevulariGetirAsync(
        string kullaniciId, bool adminMi, bool veterinerMi, RandevuDurumu? durumFiltresi = null)
    {
        var sorgu = _context.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking()
            .AsQueryable();

        // role göre veri kapatma
        if (adminMi)
        {
            // her şeyi admin görsün 
        }
        else if (veterinerMi)
        {
            sorgu = sorgu.Where(r => r.Veteriner.KullaniciId == kullaniciId);
        }
        else
        {
            sorgu = sorgu.Where(r => r.EvcilHayvan.SahipId == kullaniciId);
        }

        if (durumFiltresi.HasValue)
            sorgu = sorgu.Where(r => r.Durum == durumFiltresi.Value);

        return await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public async Task<(bool Bulundu, bool Yetkili, Randevu? Kayit)> RandevuGetirAsync(
        int id, string kullaniciId, bool adminMi, bool veterinerMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h.Sahip)
            .Include(r => r.Veteriner)
                .ThenInclude(v => v.Klinik)
            .Include(r => r.Hizmet)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null)
            return (false, true, null);

        // idor - admin, ilgili veteriner veya hayvan sahibi dışındakiler erişemez
        var yetkili = adminMi
            || (veterinerMi && randevu.Veteriner.KullaniciId == kullaniciId)
            || randevu.EvcilHayvan.SahipId == kullaniciId;

        if (!yetkili)
            return (true, false, null);

        return (true, true, randevu);
    }

    public async Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var sonuc = new List<UygunSaatDto>();

        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return sonuc;

        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet is null)
            return sonuc;

        //hizmeti verebilen veterinerleri ve o günkü müsaitliklerini getir
        var veterinerler = await _context.Veterinerler
            .Include(v => v.Musaitlikler)
            .AsNoTracking()
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);

        // aktif randevuları tek sorguda çek
        var aktifRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.BaslangicZamani >= gunBaslangic
                     && r.BaslangicZamani < gunBitis
                     && r.Durum != RandevuDurumu.Reddedildi
                     && r.Durum != RandevuDurumu.IptalEdildi)
            .ToListAsync();

        var simdi = DateTime.Now;

        foreach (var vet in veterinerler)
        {
            var gunlukMusaitlikler = vet.Musaitlikler
                .Where(m => m.HaftaninGunu == tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .ToList();

            var vetRandevulari = aktifRandevular
                .Where(r => r.VeterinerId == vet.Id)
                .ToList();

            foreach (var musaitlik in gunlukMusaitlikler)
            {
                var slotBaslangic = tarih.ToDateTime(musaitlik.BaslangicSaati);
                var mesaiBitis = tarih.ToDateTime(musaitlik.BitisSaati);

                // 30 dakikalık aralıklarla hizmet süresinin sığdığı boş slotları tara
                while (slotBaslangic.AddMinutes(hizmet.SureDakika) <= mesaiBitis)
                {
                    var slotBitis = slotBaslangic.AddMinutes(hizmet.SureDakika);

                    if (slotBaslangic > simdi)
                    {
                        var cakisiyorMu = vetRandevulari.Any(r =>
                        {
                            var mevcutBitis = r.BaslangicZamani.AddMinutes(r.SureDakika);
                            return r.BaslangicZamani < slotBitis && slotBaslangic < mevcutBitis;
                        });

                        if (!cakisiyorMu)
                        {
                            sonuc.Add(new UygunSaatDto
                            {
                                VeterinerId = vet.Id,
                                VeterinerAdSoyad = vet.AdSoyad,
                                UzmanlikAlani = vet.UzmanlikAlani,
                                BaslangicSaati = slotBaslangic.ToString("HH:mm"),
                                BitisSaati = slotBitis.ToString("HH:mm")
                            });
                        }
                    }

                    slotBaslangic = slotBaslangic.AddMinutes(30);
                }
            }
        }

        return sonuc;
    }

    public async Task<(bool Basarili, bool Yetkisiz, int? RandevuId, string? HataMesaji)> RandevuOlusturAsync(
        RandevuOlusturViewModel model, string kullaniciId, bool yetkiliRolMu)
    {
        var baslangic = model.Tarih.ToDateTime(model.Saat);
        if (baslangic <= DateTime.Now)
            return (false, false, null, "Geçmiş bir tarih veya saate randevu alınamaz.");

        var hayvan = await _context.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
        if (hayvan is null)
            return (false, false, null, "Seçilen evcil hayvan bulunamadı.");

        if (!yetkiliRolMu && hayvan.SahipId != kullaniciId)
            return (false, true, null, "Başka bir üyeye ait evcil hayvan için randevu alamazsınız.");

        var hizmet = await _context.Hizmetler.FindAsync(model.HizmetId);
        if (hizmet is null)
            return (false, false, null, "Seçilen hizmet bulunamadı.");

        var veteriner = await _context.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == model.VeterinerId);

        if (veteriner is null)
            return (false, false, null, "Seçilen veteriner hekim bulunamadı.");

        if (!veteriner.Hizmetler.Any(h => h.Id == model.HizmetId))
            return (false, false, null, $"{veteriner.AdSoyad}, '{hizmet.Ad}' hizmetini vermemektedir.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
            return (false, false, null, "Randevu bitiş saati gün sonunu aşamaz.");

        var bitisSaati = TimeOnly.FromDateTime(bitis);

        // hekimin seçilen gün ve saatte müsaitlik kontrolü
        var musaitMi = veteriner.Musaitlikler.Any(m =>
            m.HaftaninGunu == model.Tarih.DayOfWeek
            && m.BaslangicSaati <= model.Saat
            && m.BitisSaati >= bitisSaati);

        if (!musaitMi)
        {
            return (false, false, null,
                $"{veteriner.AdSoyad}, seçilen gün ve {model.Saat:HH:mm}-{bitisSaati:HH:mm} aralığında (hizmet süresi: {hizmet.SureDakika} dk) çalışmamaktadır.");
        }

        // aynı hekimdeki aktif randevularla çakışma kontrolü
        var gunBaslangic = model.Tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);

        var vetGunlukRandevulari = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == model.VeterinerId
                     && r.BaslangicZamani >= gunBaslangic
                     && r.BaslangicZamani < gunBitis
                     && r.Durum != RandevuDurumu.Reddedildi
                     && r.Durum != RandevuDurumu.IptalEdildi)
            .ToListAsync();

        var cakisanRandevu = vetGunlukRandevulari.FirstOrDefault(r =>
        {
            var mevcutBitis = r.BaslangicZamani.AddMinutes(r.SureDakika);
            return r.BaslangicZamani < bitis && baslangic < mevcutBitis;
        });

        if (cakisanRandevu is not null)
        {
            var cakisanBitis = cakisanRandevu.BaslangicZamani.AddMinutes(cakisanRandevu.SureDakika);
            return (false, false, null,
                $"Randevu çakışması: {veteriner.AdSoyad} için {cakisanRandevu.BaslangicZamani:HH:mm}-{cakisanBitis:HH:mm} arasında başka bir randevu bulunuyor.");
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = model.EvcilHayvanId,
            VeterinerId = model.VeterinerId,
            HizmetId = model.HizmetId,
            BaslangicZamani = baslangic,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            OlusturulmaTarihi = DateTime.UtcNow
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return (true, false, randevu.Id, null);
    }

    public async Task<(bool Basarili, bool Yetkisiz, string? HataMesaji)> DurumGuncelleAsync(
        int randevuId, RandevuDurumu yeniDurum, string kullaniciId, bool adminMi, bool veterinerMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu is null)
            return (false, false, "Randevu bulunamadı.");

        var ilgiliVeterinerMi = veterinerMi && randevu.Veteriner.KullaniciId == kullaniciId;
        var sahibiMi = randevu.EvcilHayvan.SahipId == kullaniciId;

        if (yeniDurum is RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi)
        {
            if (!adminMi && !ilgiliVeterinerMi)
                return (false, true, "Randevu onaylama veya reddetme yetkiniz yok.");

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return (false, false, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir veya reddedilebilir.");
        }
        else if (yeniDurum == RandevuDurumu.IptalEdildi)
        {
            if (!adminMi && !ilgiliVeterinerMi && !sahibiMi)
                return (false, true, "Bu randevuyu iptal etme yetkiniz yok.");

            if (randevu.Durum is RandevuDurumu.Tamamlandi or RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi)
                return (false, false, "Bu durumdaki bir randevu iptal edilemez.");
        }
        else if (yeniDurum == RandevuDurumu.Tamamlandi)
        {
            if (!adminMi && !ilgiliVeterinerMi)
                return (false, true, "Randevuyu tamamlama yetkiniz yok.");

            if (randevu.Durum != RandevuDurumu.Onaylandi)
                return (false, false, "Yalnızca onaylanmış randevular tamamlanabilir.");
        }

        randevu.Durum = yeniDurum;
        await _context.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<(bool Basarili, bool Yetkisiz, string? HataMesaji)> MuayeneNotuKaydetAsync(
        MuayeneNotuViewModel model, string kullaniciId, bool adminMi, bool veterinerMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == model.RandevuId);

        if (randevu is null)
            return (false, false, "Randevu bulunamadı.");

        var ilgiliVeterinerMi = veterinerMi && randevu.Veteriner.KullaniciId == kullaniciId;
        if (!adminMi && !ilgiliVeterinerMi)
            return (false, true, "Bu randevu için muayene notu girme yetkiniz yok.");

        if (randevu.Durum is not (RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi))
            return (false, false, "Muayene notu yalnızca onaylanmış veya tamamlanmış randevulara girilebilir.");

        randevu.MuayeneNotu = model.MuayeneNotu.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;

        await _context.SaveChangesAsync();
        return (true, false, null);
    }

    public async Task<(bool Basarili, bool Yetkisiz, string? HataMesaji)> RandevuSilAsync(
        int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu is null)
            return (false, false, "Randevu bulunamadı.");

        var sahibiMi = randevu.EvcilHayvan.SahipId == kullaniciId;
        if (!adminMi && !sahibiMi)
            return (false, true, "Bu randevuyu silme yetkiniz yok.");

        if (!adminMi && randevu.Durum is RandevuDurumu.Onaylandi or RandevuDurumu.Tamamlandi)
            return (false, false, "Onaylanmış veya tamamlanmış randevular silinemez; onaylı randevuyu iptal edebilirsiniz.");

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();
        return (true, false, null);
    }
}