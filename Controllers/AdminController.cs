using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Admin
    public async Task<IActionResult> Index()
    {
        var model = new AdminPanelViewModel
        {
            KlinikSayisi = await _context.Klinikler.CountAsync(),
            HizmetSayisi = await _context.Hizmetler.CountAsync(),
            VeterinerSayisi = await _context.Veterinerler.CountAsync(),
            UyeSayisi = (await _userManager.GetUsersInRoleAsync(RolVeAdminOlusturucu.Uye)).Count
        };
        return View(model);
    }
}