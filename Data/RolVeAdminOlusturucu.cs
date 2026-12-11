using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Data
{
    // Uygulama ilk açıldığında rolleri ve admin hesabını oluşturur
    public static class RolVeAdminOlusturucu
    {
        public const string Admin = "Admin";
        public const string Veteriner = "Veteriner";
        public const string Uye = "Uye";

        public static async Task OlusturAsync(IServiceProvider servisler)
        {
            var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
            var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<IdentityUser>>();

            // 1) Üç rolü oluştur (yoksa)
            foreach (var rol in new[] { Admin, Veteriner, Uye })
            {
                if (!await rolYoneticisi.RoleExistsAsync(rol))
                {
                    await rolYoneticisi.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2) Admin hesabını oluştur (ödevde istenen: ogrencinumarasi@sakarya.edu.tr / sau)
            const string adminEmail = "g221210574@sakarya.edu.tr";
            var admin = await kullaniciYoneticisi.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };
                await kullaniciYoneticisi.CreateAsync(admin, "sau");
            }

            // 3) Admin rolünü ata
            if (!await kullaniciYoneticisi.IsInRoleAsync(admin, Admin))
            {
                await kullaniciYoneticisi.AddToRoleAsync(admin, Admin);
            }
        }
    }
}