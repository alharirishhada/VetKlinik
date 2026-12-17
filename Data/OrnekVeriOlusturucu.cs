using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    // =====================================================================
    // Örnek veri (Seed Data)
    // Uygulama boş bir veritabanıyla ilk kez çalıştığında örnek veri ekler.
    // Böylece proje GitHub'dan indirilip çalıştırıldığında sistem hemen
    // denenebilir (veritabanı dosyası depoya konmadığı için).
    // =====================================================================
    public static class OrnekVeriOlusturucu
    {
        // Örnek hesapların ortak parolası
        private const string OrnekParola = "123";

        public static async Task OlusturAsync(IServiceProvider servisler)
        {
            var context = servisler.GetRequiredService<ApplicationDbContext>();
            var userManager = servisler.GetRequiredService<UserManager<IdentityUser>>();

            // Klinik zaten varsa veri daha önce eklenmiştir -> tekrar ekleme
            if (await context.Klinikler.AnyAsync())
                return;

            // ---------- 1) Klinik ----------
            var klinik = new Klinik
            {
                Ad = "Pati Veteriner Kliniği",
                Adres = "Serdivan, Sakarya",
                Telefon = "0264 555 00 00",
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(18, 0)
            };
            context.Klinikler.Add(klinik);
            await context.SaveChangesAsync();

            // ---------- 2) Hizmetler (süre ve ücret ile) ----------
            var genelMuayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Rutin sağlık kontrolü", SureDakika = 30, Ucret = 500m, KlinikId = klinik.Id };
            var asilama = new Hizmet { Ad = "Aşılama", Aciklama = "Karma, kuduz ve diğer aşılar", SureDakika = 20, Ucret = 350m, KlinikId = klinik.Id };
            var kanTahlili = new Hizmet { Ad = "Kan Tahlili", Aciklama = "Kan örneği alma ve analiz", SureDakika = 15, Ucret = 400m, KlinikId = klinik.Id };
            var kisirlastirma = new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Cerrahi kısırlaştırma operasyonu", SureDakika = 120, Ucret = 3000m, KlinikId = klinik.Id };
            var disTemizligi = new Hizmet { Ad = "Diş Temizliği", Aciklama = "Diş taşı temizliği", SureDakika = 60, Ucret = 1500m, KlinikId = klinik.Id };
            var tiras = new Hizmet { Ad = "Tıraş ve Bakım", Aciklama = "Tüy kesimi ve bakım", SureDakika = 45, Ucret = 600m, KlinikId = klinik.Id };

            context.Hizmetler.AddRange(genelMuayene, asilama, kanTahlili, kisirlastirma, disTemizligi, tiras);
            await context.SaveChangesAsync();

            // ---------- 3) Veteriner giriş hesapları ----------
            var ayseHesap = await KullaniciOlusturAsync(userManager, "ayse@vetklinik.com", "Veteriner");
            var mehmetHesap = await KullaniciOlusturAsync(userManager, "mehmet@vetklinik.com", "Veteriner");
            var zeynepHesap = await KullaniciOlusturAsync(userManager, "zeynep@vetklinik.com", "Veteriner");

            // ---------- 4) Veterinerler (uzmanlık + verdikleri hizmetler) ----------
            var ayse = new Veteriner
            {
                AdSoyad = "Dr. Ayşe Yılmaz",
                Uzmanlik = "Dahiliye",
                Telefon = "0532 111 11 11",
                KlinikId = klinik.Id,
                KullaniciId = ayseHesap.Id,
                Hizmetler = new List<Hizmet> { genelMuayene, asilama, kanTahlili }
            };
            var mehmet = new Veteriner
            {
                AdSoyad = "Dr. Mehmet Kaya",
                Uzmanlik = "Cerrahi",
                Telefon = "0532 222 22 22",
                KlinikId = klinik.Id,
                KullaniciId = mehmetHesap.Id,
                Hizmetler = new List<Hizmet> { genelMuayene, kisirlastirma, disTemizligi }
            };
            var zeynep = new Veteriner
            {
                AdSoyad = "Dr. Zeynep Demir",
                Uzmanlik = "Dermatoloji",
                Telefon = "0532 333 33 33",
                KlinikId = klinik.Id,
                KullaniciId = zeynepHesap.Id,
                Hizmetler = new List<Hizmet> { genelMuayene, asilama, tiras }
            };
            context.Veterinerler.AddRange(ayse, mehmet, zeynep);
            await context.SaveChangesAsync();

            // ---------- 5) Müsaitlik saatleri ----------
            context.MusaitlikSaatleri.AddRange(
                Musaitlik(ayse.Id, DayOfWeek.Monday, 9, 13),
                Musaitlik(ayse.Id, DayOfWeek.Wednesday, 9, 13),
                Musaitlik(ayse.Id, DayOfWeek.Friday, 14, 18),
                Musaitlik(mehmet.Id, DayOfWeek.Tuesday, 9, 17),
                Musaitlik(mehmet.Id, DayOfWeek.Thursday, 9, 17),
                Musaitlik(zeynep.Id, DayOfWeek.Monday, 14, 18),
                Musaitlik(zeynep.Id, DayOfWeek.Wednesday, 14, 18),
                Musaitlik(zeynep.Id, DayOfWeek.Saturday, 10, 14));
            await context.SaveChangesAsync();

            // ---------- 6) Üyeler ve evcil hayvanları ----------
            var uye1 = await KullaniciOlusturAsync(userManager, "uye1@test.com", "Uye");
            var uye2 = await KullaniciOlusturAsync(userManager, "uye2@test.com", "Uye");

            var pamuk = new EvcilHayvan { Ad = "Pamuk", Tur = "Kedi", Irk = "Tekir", DogumTarihi = new DateOnly(2022, 3, 10), Kilo = 4.2, SahipId = uye1.Id };
            var karabas = new EvcilHayvan { Ad = "Karabaş", Tur = "Köpek", Irk = "Kangal", DogumTarihi = new DateOnly(2020, 6, 1), Kilo = 35, SahipId = uye1.Id };
            var mavis = new EvcilHayvan { Ad = "Maviş", Tur = "Kuş", Irk = "Muhabbet Kuşu", DogumTarihi = new DateOnly(2023, 1, 15), Kilo = 0.04, SahipId = uye1.Id };
            var boncuk = new EvcilHayvan { Ad = "Boncuk", Tur = "Kedi", Irk = "Van Kedisi", DogumTarihi = new DateOnly(2021, 9, 5), Kilo = 3.8, SahipId = uye2.Id };
            var findik = new EvcilHayvan { Ad = "Fındık", Tur = "Tavşan", Irk = "Hollanda Lop", DogumTarihi = new DateOnly(2023, 4, 20), Kilo = 1.6, SahipId = uye2.Id };

            context.EvcilHayvanlar.AddRange(pamuk, karabas, mavis, boncuk, findik);
            await context.SaveChangesAsync();

            // ---------- 7) Aşı kayıtları (tarihler bugüne göre hesaplanır) ----------
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            context.AsiKayitlari.AddRange(
                // Planlandı (ileri tarihli sonraki doz)
                new AsiKaydi { EvcilHayvanId = karabas.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = bugun.AddMonths(-2), SonrakiDozTarihi = bugun.AddMonths(10) },
                // Yaklaşıyor (sonraki doz 10 gün sonra)
                new AsiKaydi { EvcilHayvanId = pamuk.Id, AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddDays(-20), SonrakiDozTarihi = bugun.AddDays(10) },
                // Gecikmiş (sonraki doz tarihi geçmiş)
                new AsiKaydi { EvcilHayvanId = boncuk.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = bugun.AddYears(-1), SonrakiDozTarihi = bugun.AddDays(-5) },
                // Tek doz (sonraki doz yok)
                new AsiKaydi { EvcilHayvanId = mavis.Id, AsiAdi = "İç Parazit", YapildigiTarih = bugun.AddDays(-7), SonrakiDozTarihi = null });
            await context.SaveChangesAsync();

            // ---------- 8) Randevular (farklı durumlarda) ----------
            context.Randevular.AddRange(
                RandevuOlustur(pamuk, genelMuayene, ayse, SonrakiGun(DayOfWeek.Monday).AddHours(11).AddMinutes(30), RandevuDurumu.Bekliyor),
                RandevuOlustur(karabas, disTemizligi, mehmet, SonrakiGun(DayOfWeek.Tuesday).AddHours(11), RandevuDurumu.Onaylandi),
                RandevuOlustur(boncuk, tiras, zeynep, SonrakiGun(DayOfWeek.Saturday).AddHours(11), RandevuDurumu.Bekliyor),
                RandevuOlustur(mavis, asilama, ayse, OncekiGun(DayOfWeek.Wednesday).AddHours(10), RandevuDurumu.Tamamlandi,
                    "Genel durumu iyi. İç parazit uygulaması yapıldı."));
            await context.SaveChangesAsync();
        }

        // Kullanıcı yoksa oluşturur ve istenen rolü verir
        private static async Task<IdentityUser> KullaniciOlusturAsync(UserManager<IdentityUser> userManager, string email, string rol)
        {
            var kullanici = await userManager.FindByEmailAsync(email);
            if (kullanici == null)
            {
                kullanici = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                var sonuc = await userManager.CreateAsync(kullanici, OrnekParola);
                if (!sonuc.Succeeded)
                    throw new InvalidOperationException(string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            }

            // UyeUserManager yeni hesaplara otomatik "Uye" rolü verir;
            // veteriner hesaplarında bu rol kaldırılır
            if (rol != "Uye" && await userManager.IsInRoleAsync(kullanici, "Uye"))
                await userManager.RemoveFromRoleAsync(kullanici, "Uye");

            if (!await userManager.IsInRoleAsync(kullanici, rol))
                await userManager.AddToRoleAsync(kullanici, rol);

            return kullanici;
        }

        private static MusaitlikSaati Musaitlik(int veterinerId, DayOfWeek gun, int baslangic, int bitis) => new MusaitlikSaati
        {
            VeterinerId = veterinerId,
            Gun = gun,
            BaslangicSaati = new TimeOnly(baslangic, 0),
            BitisSaati = new TimeOnly(bitis, 0)
        };

        // Süre ve ücret, randevu anındaki hizmet bilgisinden kopyalanır
        private static Randevu RandevuOlustur(EvcilHayvan hayvan, Hizmet hizmet, Veteriner veteriner,
            DateTime baslangic, RandevuDurumu durum, string? muayeneNotu = null) => new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                HizmetId = hizmet.Id,
                VeterinerId = veteriner.Id,
                BaslangicZamani = baslangic,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = durum,
                MuayeneNotu = muayeneNotu,
                OlusturmaTarihi = DateTime.Now
            };

        // Bugünden sonraki ilk belirtilen gün (ör. bir sonraki Pazartesi)
        private static DateTime SonrakiGun(DayOfWeek gun)
        {
            var bugun = DateTime.Today;
            int fark = ((int)gun - (int)bugun.DayOfWeek + 7) % 7;
            return bugun.AddDays(fark == 0 ? 7 : fark);
        }

        // Bugünden önceki son belirtilen gün (ör. geçen Çarşamba)
        private static DateTime OncekiGun(DayOfWeek gun)
        {
            var bugun = DateTime.Today;
            int fark = ((int)bugun.DayOfWeek - (int)gun + 7) % 7;
            return bugun.AddDays(-(fark == 0 ? 7 : fark));
        }
    }
}