using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp
{
    // MCP ARAÇLARI: Bir yapay zekâ asistanının çağırabileceği araçlar.
    // MVC sayfaları ve REST API ile AYNI servis katmanını kullanır (iş kuralları tek yerde).
    [McpServerToolType]
    public class VetKlinikMcpAraclari
    {
        private readonly ApplicationDbContext _context;
        private readonly RandevuServisi _randevuServisi;
        private readonly AsiServisi _asiServisi;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VetKlinikMcpAraclari(ApplicationDbContext context,
                                    RandevuServisi randevuServisi,
                                    AsiServisi asiServisi,
                                    IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
            _httpContextAccessor = httpContextAccessor;
        }

        // MCP anahtarıyla doğrulanmış kullanıcı
        private ClaimsPrincipal Kullanici => _httpContextAccessor.HttpContext!.User;
        private string KullaniciId => Kullanici.FindFirstValue(ClaimTypes.NameIdentifier)!;
        private bool AdminMi => Kullanici.IsInRole("Admin");

        private static readonly JsonSerializerOptions JsonAyarlari = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping   // Türkçe karakterler bozulmasın
        };

        private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonAyarlari);

        private static bool TarihCoz(string metin, out DateOnly tarih) =>
            DateOnly.TryParseExact(metin.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tarih);

        // Hizmeti numarasıyla veya adıyla bulur
        private async Task<Hizmet?> HizmetBulAsync(string hizmet)
        {
            var hizmetler = await _context.Hizmetler.ToListAsync();
            var aranan = hizmet.Trim();

            if (int.TryParse(aranan, out var id))
                return hizmetler.FirstOrDefault(h => h.Id == id);

            return hizmetler.FirstOrDefault(h => string.Equals(h.Ad, aranan, StringComparison.OrdinalIgnoreCase))
                ?? hizmetler.FirstOrDefault(h => h.Ad.Contains(aranan, StringComparison.OrdinalIgnoreCase));
        }

        // GÜVENLİK: sadece kullanıcının kendi hayvanları (admin hepsini görür)
        private async Task<List<string>> HayvanAdlariAsync()
        {
            var kullaniciId = KullaniciId;
            var adminMi = AdminMi;
            return await _context.EvcilHayvanlar
                .Where(e => adminMi || e.SahipId == kullaniciId)
                .OrderBy(e => e.Ad)
                .Select(e => e.Ad)
                .ToListAsync();
        }

        // ==================================================================
        // ARAÇ 1: uygun_saatler — o gün boş olan hekim ve saatleri listeler
        // ==================================================================
        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirli bir tarihte, seçilen hizmet için boş olan veteriner hekimleri ve saatleri listeler.")]
        public async Task<string> UygunSaatler(
            [Description("Hizmet adı (ör. 'Genel Muayene', 'Aşılama') veya hizmet numarası")] string hizmet,
            [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-16)")] string tarih)
        {
            if (!TarihCoz(tarih, out var gun))
                return "Geçersiz tarih. Lütfen yyyy-MM-dd biçiminde yazın (ör. 2026-12-16).";

            var hizmetKaydi = await HizmetBulAsync(hizmet);
            if (hizmetKaydi == null)
            {
                var adlar = await _context.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToListAsync();
                return $"'{hizmet}' adında bir hizmet bulunamadı. Mevcut hizmetler: {string.Join(", ", adlar)}.";
            }

            // İş kuralları serviste (MVC ve API ile ortak)
            var saatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetKaydi.Id, gun);
            var gunAdi = MusaitlikSaati.GunAdi(gun.DayOfWeek);

            if (!saatler.Any())
                return $"{gun:dd.MM.yyyy} ({gunAdi}) tarihinde '{hizmetKaydi.Ad}' hizmeti için uygun saat bulunamadı.";

            return Json(new
            {
                hizmet = hizmetKaydi.Ad,
                sureDakika = hizmetKaydi.SureDakika,
                tarih = gun.ToString("yyyy-MM-dd"),
                gun = gunAdi,
                hekimler = saatler
                    .GroupBy(s => new { s.VeterinerId, s.VeterinerAdi })
                    .Select(g => new
                    {
                        veterinerId = g.Key.VeterinerId,
                        veteriner = g.Key.VeterinerAdi,
                        saatler = g.Select(s => s.Baslangic.ToString("HH:mm")).ToList()
                    })
            });
        }

        // ==================================================================
        // ARAÇ 2: asi_takvimi — evcil hayvanın geçmiş ve yaklaşan aşıları
        // ==================================================================
        [McpServerTool(Name = "asi_takvimi")]
        [Description("Kullanıcının evcil hayvanının geçmiş aşılarını ve yaklaşan (sonraki doz) aşılarını döner.")]
        public async Task<string> AsiTakvimi(
            [Description("Evcil hayvanın adı (ör. 'Pamuk')")] string hayvanAdi)
        {
            // GÜVENLİK: sadece MCP anahtarının sahibi olan kullanıcının hayvanlarında aranır
            var sonuc = await _asiServisi.AsiTakvimiGetirAsync(KullaniciId, AdminMi, hayvanAdi: hayvanAdi);

            if (!sonuc.Any())
            {
                var hayvanlar = await HayvanAdlariAsync();
                return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı." +
                       (hayvanlar.Any() ? $" Hayvanlarınız: {string.Join(", ", hayvanlar)}." : " Kayıtlı hayvanınız yok.");
            }

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            return Json(sonuc.Select(h => new
            {
                hayvan = h.HayvanAdi,
                gecmisAsilar = h.GecmisAsilar.Select(a => new
                {
                    asi = a.AsiAdi,
                    tarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    sonrakiDoz = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd")
                }),
                yaklasanAsilar = h.YaklasanAsilar.Select(a => new
                {
                    asi = a.AsiAdi,
                    sonrakiDoz = a.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd"),
                    kalanGun = a.SonrakiDozTarihi!.Value.DayNumber - bugun.DayNumber
                })
            }));
        }

        // ==================================================================
        // ARAÇ 3: randevu_olustur — "Bekliyor" durumunda randevu oluşturur (VERİ YAZAR)
        // ==================================================================
        [McpServerTool(Name = "randevu_olustur")]
        [Description("Evcil hayvan için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse veya çakışma varsa nedenini açıklar.")]
        public async Task<string> RandevuOlustur(
            [Description("Evcil hayvanın adı (ör. 'Pamuk')")] string hayvanAdi,
            [Description("Hizmet adı veya numarası (ör. 'Genel Muayene')")] string hizmet,
            [Description("Veteriner numarası (uygun_saatler aracının döndürdüğü veterinerId)")] int veterinerId,
            [Description("Tarih, yyyy-MM-dd biçiminde (ör. 2026-12-16)")] string tarih,
            [Description("Saat, SS:dd biçiminde (ör. 10:30)")] string saat)
        {
            if (!Kullanici.IsInRole("Uye") && !AdminMi)
                return "Randevu oluşturma yetkiniz yok (sadece üyeler randevu alabilir).";

            if (!TarihCoz(tarih, out var gun))
                return "Geçersiz tarih. Lütfen yyyy-MM-dd biçiminde yazın (ör. 2026-12-16).";

            if (!TimeOnly.TryParseExact(saat.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicSaati))
                return "Geçersiz saat. Lütfen SS:dd biçiminde yazın (ör. 10:30).";

            // GÜVENLİK: hayvan sadece kullanıcının kendi hayvanları arasında aranır
            var kullaniciId = KullaniciId;
            var adminMi = AdminMi;
            var ad = hayvanAdi.Trim().ToLower();

            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => (adminMi || e.SahipId == kullaniciId) && e.Ad.ToLower() == ad);

            if (hayvan == null)
            {
                var hayvanlar = await HayvanAdlariAsync();
                return $"'{hayvanAdi}' adında size ait bir evcil hayvan bulunamadı." +
                       (hayvanlar.Any() ? $" Hayvanlarınız: {string.Join(", ", hayvanlar)}." : "");
            }

            var hizmetKaydi = await HizmetBulAsync(hizmet);
            if (hizmetKaydi == null)
                return $"'{hizmet}' adında bir hizmet bulunamadı.";

            // Tüm kurallar (müsaitlik, çakışma, hizmet süresi) serviste — MVC ve API ile ortak
            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                hayvan.Id, hizmetKaydi.Id, veterinerId, gun.ToDateTime(baslangicSaati), kullaniciId, adminMi);

            if (!sonuc.Basarili)
                return $"Randevu oluşturulamadı: {sonuc.Hata}";

            var randevu = sonuc.Randevu!;
            var veteriner = await _context.Veterinerler.FindAsync(veterinerId);

            return Json(new
            {
                mesaj = "Randevu oluşturuldu. Klinik onayı bekleniyor.",
                randevuId = randevu.Id,
                hayvan = hayvan.Ad,
                hizmet = hizmetKaydi.Ad,
                veteriner = veteriner?.AdSoyad,
                baslangic = randevu.BaslangicZamani.ToString("yyyy-MM-dd HH:mm"),
                bitis = randevu.BitisZamani.ToString("HH:mm"),
                ucret = randevu.Ucret,
                durum = randevu.Durum.Ad()
            });
        }
    }
}