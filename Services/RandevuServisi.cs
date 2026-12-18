using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    // Uygun bir randevu saati (hekim + başlangıç zamanı)
    public record UygunSaat(int VeterinerId, string VeterinerAdi, DateTime Baslangic);

    // Randevu oluşturma / güncelleme sonucu: başarılı mı, değilse neden?
    public class RandevuSonucu
    {
        public bool Basarili { get; private set; }
        public string? Hata { get; private set; }
        public Randevu? Randevu { get; private set; }

        public static RandevuSonucu Basari(Randevu randevu) => new() { Basarili = true, Randevu = randevu };
        public static RandevuSonucu Hatali(string mesaj) => new() { Basarili = false, Hata = mesaj };
    }

    // RANDEVU İŞ KURALLARI — TEK YERDE
    // MVC sayfaları, REST API ve MCP araçları bu servisi kullanır.
    public class RandevuServisi
    {
        private readonly ApplicationDbContext _context;

        // Uygun saatler kaç dakikada bir listelensin
        public const int SaatAraligiDakika = 15;

        public RandevuServisi(ApplicationDbContext context)
        {
            _context = context;
        }

        // Aktif (yer kaplayan) randevular: bekleyen ve onaylanan
        private static bool AktifMi(Randevu r) =>
            r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi;

        // Bir gündeki aktif randevuları getirir
        private async Task<List<Randevu>> GunRandevulariAsync(DateOnly tarih)
        {
            var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
            var gunBitis = gunBaslangic.AddDays(1);

            return await _context.Randevular
                .Where(r => r.BaslangicZamani >= gunBaslangic && r.BaslangicZamani < gunBitis
                         && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .ToListAsync();
        }

        // ------------------------------------------------------------------
        // Belirli bir tarihte, seçilen hizmet için uygun hekim ve saatleri getirir
        // ------------------------------------------------------------------
        public async Task<List<UygunSaat>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
        {
            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null) return new List<UygunSaat>();

            // Bu hizmeti verebilen veterinerler
            var veterinerler = await _context.Veterinerler
                .Include(v => v.MusaitlikSaatleri)
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .Where(v => veterinerId == null || v.Id == veterinerId)
                .ToListAsync();

            var mevcutRandevular = await GunRandevulariAsync(tarih);
            var simdi = DateTime.Now;
            var sonuc = new List<UygunSaat>();

            foreach (var veteriner in veterinerler)
            {
                // O günkü müsaitlik aralıkları
                foreach (var aralik in veteriner.MusaitlikSaatleri.Where(m => m.Gun == tarih.DayOfWeek))
                {
                    var aralikBaslangic = tarih.ToDateTime(aralik.BaslangicSaati);
                    var aralikBitis = tarih.ToDateTime(aralik.BitisSaati);

                    // Hizmet süresi aralığın içine sığdığı sürece her 15 dakikayı dene
                    for (var baslangic = aralikBaslangic;
                         baslangic.AddMinutes(hizmet.SureDakika) <= aralikBitis;
                         baslangic = baslangic.AddMinutes(SaatAraligiDakika))
                    {
                        if (baslangic <= simdi) continue;   // geçmiş saatler olmaz

                        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                        // Çakışma: A.başlangıç < B.bitiş VE B.başlangıç < A.bitiş
                        bool dolu = mevcutRandevular.Any(r =>
                            r.VeterinerId == veteriner.Id &&
                            baslangic < r.BitisZamani && r.BaslangicZamani < bitis);

                        if (!dolu)
                        {
                            sonuc.Add(new UygunSaat(veteriner.Id, veteriner.AdSoyad, baslangic));
                        }
                    }
                }
            }

            return sonuc.OrderBy(s => s.Baslangic).ThenBy(s => s.VeterinerAdi).ToList();
        }

        // ------------------------------------------------------------------
        // ORTAK KURALLAR: oluşturma ve güncelleme aynı kuralları kullanır.
        // Sorun yoksa null, varsa hata mesajı döner.
        // haricRandevuId: güncellemede randevunun kendisi çakışma sayılmasın diye.
        // ------------------------------------------------------------------
        private async Task<string?> KurallariKontrolEtAsync(
            EvcilHayvan hayvan, Hizmet hizmet, Veteriner veteriner, DateTime baslangic, int? haricRandevuId = null)
        {
            // Kural 1: Hekim bu hizmeti verebilmeli
            if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
                return $"{veteriner.AdSoyad} '{hizmet.Ad}' hizmetini vermemektedir.";

            // Kural 2: Geçmişe randevu alınamaz
            if (baslangic <= DateTime.Now)
                return "Geçmiş bir tarih veya saate randevu alınamaz.";

            var bitis = baslangic.AddMinutes(hizmet.SureDakika);

            // Kural 3: Randevu (hizmet süresiyle birlikte) hekimin müsaitlik aralığının içinde olmalı
            var baslangicSaati = TimeOnly.FromDateTime(baslangic);
            var bitisSaati = TimeOnly.FromDateTime(bitis);
            var gunAraliklari = veteriner.MusaitlikSaatleri
                .Where(m => m.Gun == baslangic.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati)
                .ToList();

            bool musait = bitis.Date == baslangic.Date &&
                          gunAraliklari.Any(m => m.BaslangicSaati <= baslangicSaati && bitisSaati <= m.BitisSaati);

            if (!musait)
            {
                var gunAdi = MusaitlikSaati.GunAdi(baslangic.DayOfWeek);
                var saatler = gunAraliklari.Any()
                    ? string.Join(", ", gunAraliklari.Select(m => $"{m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm}"))
                    : "bu gün çalışmıyor";

                // Başlangıç saati çalışma aralığının içinde mi? (o zaman sorun hizmet süresidir)
                bool baslangicIcerde = gunAraliklari.Any(m =>
                    m.BaslangicSaati <= baslangicSaati && baslangicSaati < m.BitisSaati);

                var neden = baslangicIcerde
                    ? $"{hizmet.SureDakika} dk süren hizmet, çalışma saati bitmeden tamamlanamıyor"
                    : "seçilen saat çalışma saatleri dışında";

                return $"{veteriner.AdSoyad} bu saatte müsait değil: {neden}. {gunAdi} günü müsaitlik: {saatler}.";
            }

            // O günün aktif randevuları (güncellenen randevunun kendisi hariç)
            var gunRandevulari = (await GunRandevulariAsync(DateOnly.FromDateTime(baslangic)))
                .Where(r => r.Id != haricRandevuId)
                .ToList();

            // Kural 4: Hekimin aynı saatte başka randevusu olmamalı (hizmet süresi dahil)
            var cakisan = gunRandevulari.FirstOrDefault(r =>
                r.VeterinerId == veteriner.Id &&
                baslangic < r.BitisZamani && r.BaslangicZamani < bitis);
            if (cakisan != null)
                return $"Seçilen saat dolu: {veteriner.AdSoyad}, {cakisan.BaslangicZamani:HH:mm}-{cakisan.BitisZamani:HH:mm} " +
                       "arasında başka bir randevuda.";

            // Kural 5: Aynı hayvanın aynı saatte başka randevusu olmamalı
            if (gunRandevulari.Any(r =>
                    r.EvcilHayvanId == hayvan.Id &&
                    baslangic < r.BitisZamani && r.BaslangicZamani < bitis))
                return $"{hayvan.Ad} için bu saatlerde zaten bir randevu var.";

            return null;   // tüm kurallar geçti
        }

        // Hekimi, hizmetleri ve müsaitlik saatleriyle birlikte getirir
        private Task<Veteriner?> VeterinerGetirAsync(int veterinerId) =>
            _context.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

        // ------------------------------------------------------------------
        // Randevu oluşturur ("Bekliyor" durumunda). Uygun değilse nedenini açıklar.
        // ------------------------------------------------------------------
        public async Task<RandevuSonucu> RandevuOlusturAsync(
            int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic,
            string kullaniciId, bool adminMi)
        {
            // Hayvan, kullanıcıya ait olmalı (admin hariç)
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && (adminMi || e.SahipId == kullaniciId));
            if (hayvan == null)
                return RandevuSonucu.Hatali("Evcil hayvan bulunamadı.");

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return RandevuSonucu.Hatali("Hizmet bulunamadı.");

            var veteriner = await VeterinerGetirAsync(veterinerId);
            if (veteriner == null)
                return RandevuSonucu.Hatali("Veteriner bulunamadı.");

            // Ortak kurallar (1–5)
            var hata = await KurallariKontrolEtAsync(hayvan, hizmet, veteriner, baslangic);
            if (hata != null)
                return RandevuSonucu.Hatali(hata);

            // Tüm kurallar geçti → randevu "Bekliyor" olarak kaydedilir
            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                BaslangicZamani = baslangic,
                SureDakika = hizmet.SureDakika,   // randevu anındaki süre
                Ucret = hizmet.Ucret,             // randevu anındaki ücret
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.Now
            };

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();

            return RandevuSonucu.Basari(randevu);
        }

        // ------------------------------------------------------------------
        // Randevuyu günceller (hizmet, hekim, tarih/saat). Aynı kurallar uygulanır.
        // Sadece bekleyen veya onaylı randevular güncellenebilir;
        // güncellenen randevu yeniden onay için "Bekliyor" durumuna döner.
        // ------------------------------------------------------------------
        public async Task<RandevuSonucu> RandevuGuncelleAsync(
            int randevuId, int hizmetId, int veterinerId, DateTime baslangic)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);
            if (randevu == null || randevu.EvcilHayvan == null)
                return RandevuSonucu.Hatali("Randevu bulunamadı.");

            if (!AktifMi(randevu))
                return RandevuSonucu.Hatali("Sadece bekleyen veya onaylanmış randevular düzenlenebilir.");

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return RandevuSonucu.Hatali("Hizmet bulunamadı.");

            var veteriner = await VeterinerGetirAsync(veterinerId);
            if (veteriner == null)
                return RandevuSonucu.Hatali("Veteriner bulunamadı.");

            // Ortak kurallar (1–5) — randevunun kendisi çakışma sayılmaz
            var hata = await KurallariKontrolEtAsync(randevu.EvcilHayvan, hizmet, veteriner, baslangic, randevu.Id);
            if (hata != null)
                return RandevuSonucu.Hatali(hata);

            randevu.HizmetId = hizmetId;
            randevu.VeterinerId = veterinerId;
            randevu.BaslangicZamani = baslangic;
            randevu.SureDakika = hizmet.SureDakika;   // yeni hizmetin süresi
            randevu.Ucret = hizmet.Ucret;             // yeni hizmetin ücreti
            randevu.Durum = RandevuDurumu.Bekliyor;    // değişiklik sonrası yeniden onay gerekir

            await _context.SaveChangesAsync();

            return RandevuSonucu.Basari(randevu);
        }
    }
}