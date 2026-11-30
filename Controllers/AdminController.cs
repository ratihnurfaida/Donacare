using System.Linq;
using System.Threading.Tasks;
using Donacare.Abstraction;
using Donacare.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Donacare.Controllers
{
    public class AdminController : Controller
    {
        private readonly DonacareContext _context;
        private readonly IAuthService _authService;

        public AdminController(DonacareContext context, IAuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        private bool IsAdmin() => HttpContext.Session.GetString("Role") == "Admin";

        public async Task<IActionResult> Dashboard()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.TotalUsers = await _context.Users.CountAsync();
            ViewBag.PendingOrganizations = await _context.Organizations.CountAsync(o => o.VerificationStatus == "Menunggu");
            ViewBag.PendingCampaigns = await _context.Campaigns.CountAsync(c => c.CampaignStatus == "Menunggu");
            ViewBag.RecentLogs = await _context.ActivityLogs
                .Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View();
        }

        public async Task<IActionResult> Users()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var users = await _context.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
            return View(users);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleUserStatus(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(id);
            if (user != null && user.Role != "Admin")
            {
                user.AccountStatus = (user.AccountStatus == "Aktif") ? "Ditangguhkan" : "Aktif";
                await _context.SaveChangesAsync();

                int adminId = HttpContext.Session.GetInt32("UserId") ?? 0;
                await _authService.LogActivityAsync(adminId, "UpdateUserStatus", $"Mengubah status akun {user.Email} menjadi {user.AccountStatus}");
            }

            return RedirectToAction("Users");
        }

        public async Task<IActionResult> Organizations()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var orgs = await _context.Organizations
                .Include(o => o.User)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
            return View(orgs);
        }

        [HttpPost]
        public async Task<IActionResult> VerifyOrganization(int id, string status)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var org = await _context.Organizations.FindAsync(id);
            if (org != null)
            {
                int adminId = HttpContext.Session.GetInt32("UserId") ?? 0;
                org.VerificationStatus = status; // Disetujui / Ditolak
                org.VerifiedBy = adminId;
                await _context.SaveChangesAsync();

                await _authService.LogActivityAsync(adminId, "VerifyOrganization", $"Organisasi '{org.OrganizationName}' diubah statusnya menjadi {status}");
            }

            return RedirectToAction("Organizations");
        }

        public async Task<IActionResult> Campaigns()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var campaigns = await _context.Campaigns
                .Include(c => c.Organization)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(campaigns);
        }

        [HttpPost]
        public async Task<IActionResult> ApproveCampaign(int id, string status)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var campaign = await _context.Campaigns.FindAsync(id);
            if (campaign != null)
            {
                int adminId = HttpContext.Session.GetInt32("UserId") ?? 0;
                campaign.CampaignStatus = status; // Aktif / Ditolak
                campaign.ApprovedBy = adminId;
                await _context.SaveChangesAsync();

                await _authService.LogActivityAsync(adminId, "VerifyCampaign", $"Kampanye '{campaign.Title}' diubah statusnya menjadi {status}");
            }

            return RedirectToAction("Campaigns");
        }

        public async Task<IActionResult> ActivityLogs()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var logs = await _context.ActivityLogs
                .Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();
            return View(logs);
        }
    }
}
