using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Data;

namespace VetKlinik.Services
{
    // MCP isteklerinde "Authorization: Bearer <anahtar>" başlığını doğrular.
    // Anahtar geçerliyse isteği o kullanıcı (ve rolleri) adına çalıştırır.
    public class McpAnahtarDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SemaAdi = "McpAnahtari";
        public const string SaglayiciAdi = "VetKlinik";
        public const string TokenAdi = "McpAnahtari";

        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public McpAnahtarDogrulayici(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager)
            : base(options, logger, encoder)
        {
            _context = context;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? baslik = Request.Headers.Authorization;
            if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return AuthenticateResult.NoResult();   // anahtar yok → 401

            var anahtar = baslik["Bearer ".Length..].Trim();

            // Anahtar, Identity'nin kullanıcı token tablosunda (AspNetUserTokens) aranır
            var token = await _context.UserTokens.FirstOrDefaultAsync(t =>
                t.LoginProvider == SaglayiciAdi && t.Name == TokenAdi && t.Value == anahtar);

            if (token == null)
                return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");

            var kullanici = await _userManager.FindByIdAsync(token.UserId);
            if (kullanici == null)
                return AuthenticateResult.Fail("Kullanıcı bulunamadı.");

            // Kullanıcının kimliği ve rolleri (Admin / Uye / Veteriner)
            var principal = await _signInManager.CreateUserPrincipalAsync(kullanici);
            return AuthenticateResult.Success(new AuthenticationTicket(principal, SemaAdi));
        }
    }
}