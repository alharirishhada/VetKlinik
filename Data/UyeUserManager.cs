using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace VetKlinik.Data
{
    // Yeni kayıt olan her kullanıcıya otomatik olarak "Uye" rolünü verir
    public class UyeUserManager : UserManager<IdentityUser>
    {
        public UyeUserManager(
            IUserStore<IdentityUser> store,
            IOptions<IdentityOptions> optionsAccessor,
            IPasswordHasher<IdentityUser> passwordHasher,
            IEnumerable<IUserValidator<IdentityUser>> userValidators,
            IEnumerable<IPasswordValidator<IdentityUser>> passwordValidators,
            ILookupNormalizer keyNormalizer,
            IdentityErrorDescriber errors,
            IServiceProvider services,
            ILogger<UserManager<IdentityUser>> logger)
            : base(store, optionsAccessor, passwordHasher, userValidators,
                   passwordValidators, keyNormalizer, errors, services, logger)
        {
        }

        // Kullanıcı oluşturulurken çağrılır (Register sayfası da bunu kullanır)
        public override async Task<IdentityResult> CreateAsync(IdentityUser user, string password)
        {
            var sonuc = await base.CreateAsync(user, password);

            // Admin hesabı hariç, yeni her kullanıcı "Uye" rolünü alır
            bool adminMi = string.Equals(user.Email, "g221210574@sakarya.edu.tr",
                                         StringComparison.OrdinalIgnoreCase);

            if (sonuc.Succeeded && !adminMi)
            {
                await AddToRoleAsync(user, RolVeAdminOlusturucu.Uye);
            }
            return sonuc;
        }
    }
}