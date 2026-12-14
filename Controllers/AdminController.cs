
using System.Linq;
using System.Threading.Tasks;
using Donacare.Abstraction;
using Donacare.Data;
using Donacare.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Donacare.Controllers
{
    public class AdminController : Controller
    {
        private readonly DonacareContext _context;
        private readonly IAuthService _authService;

        public AdminController(
            DonacareContext context,
            IAuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("Role") == "Admin";
        }

        // Dashboard Admin
        public async Task<IActionResult> Dashboard()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            ViewBag.TotalUsers = await _context.Users.CountAsync();

            ViewBag.PendingOrganizations =
                await _context.Organizations.CountAsync(
                    o => o.VerificationStatus == "Menunggu");

            ViewBag.PendingCampaigns =
                await _context.Campaigns.CountAsync(
                    c => c.CampaignStatus == "Menunggu");

            ViewBag.PendingDonations =
                await _context.PaymentVerifications.CountAsync(
                    v => v.VerificationStatus == "Menunggu");

            ViewBag.RecentLogs = await _context.ActivityLogs
                .Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt)
                .Take(5)
                .ToListAsync();

            return View();
        }

        // Daftar pengguna
        public async Task<IActionResult> Users()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var users = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            return View(users);
        }

        // Mengubah status akun pengguna
        [HttpPost]
        public async Task<IActionResult> ToggleUserStatus(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var user = await _context.Users.FindAsync(id);

            if (user != null && user.Role != "Admin")
            {
                user.AccountStatus =
                    user.AccountStatus == "Aktif"
                    ? "Ditangguhkan"
                    : "Aktif";

                await _context.SaveChangesAsync();

                int adminId =
                    HttpContext.Session.GetInt32("UserId") ?? 0;

                await _authService.LogActivityAsync(
                    adminId,
                    "UpdateUserStatus",
                    $"Mengubah status akun {user.Email} menjadi {user.AccountStatus}"
                );
            }

            return RedirectToAction("Users");
        }

        // Daftar organisasi
        public async Task<IActionResult> Organizations()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var orgs = await _context.Organizations
                .Include(o => o.User)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(orgs);
        }

        // Verifikasi organisasi
        [HttpPost]
        public async Task<IActionResult> VerifyOrganization(
            int id,
            string status)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var org = await _context.Organizations.FindAsync(id);

            if (org != null)
            {
                int adminId =
                    HttpContext.Session.GetInt32("UserId") ?? 0;

                org.VerificationStatus = status;
                org.VerifiedBy = adminId;

                await _context.SaveChangesAsync();

                await _authService.LogActivityAsync(
                    adminId,
                    "VerifyOrganization",
                    $"Organisasi '{org.OrganizationName}' diubah statusnya menjadi {status}"
                );
            }

            return RedirectToAction("Organizations");
        }

        // Daftar kampanye
        public async Task<IActionResult> Campaigns()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var campaigns = await _context.Campaigns
                .Include(c => c.Organization)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(campaigns);
        }

        // Rincian kampanye untuk membantu Admin memeriksa kelayakan pengajuan.
        public async Task<IActionResult> CampaignDetails(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var campaign = await _context.Campaigns
                .AsNoTracking()
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (campaign == null)
                return NotFound();

            return View(campaign);
        }

        // Persetujuan kampanye
        [HttpPost]
        public async Task<IActionResult> ApproveCampaign(
            int id,
            string status)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var campaign = await _context.Campaigns.FindAsync(id);

            if (campaign != null)
            {
                int adminId =
                    HttpContext.Session.GetInt32("UserId") ?? 0;

                campaign.CampaignStatus = status;
                campaign.ApprovedBy = adminId;

                await _context.SaveChangesAsync();

                await _authService.LogActivityAsync(
                    adminId,
                    "VerifyCampaign",
                    $"Kampanye '{campaign.Title}' diubah statusnya menjadi {status}"
                );
            }

            return RedirectToAction("Campaigns");
        }

        // ==========================================
        // VERIFIKASI BUKTI PEMBAYARAN DONASI
        // ==========================================

        // Menampilkan daftar bukti pembayaran
        public async Task<IActionResult> VerifikasiDonasi()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var verifications = await _context.PaymentVerifications
                .Include(v => v.Donation)
                    .ThenInclude(d => d!.Campaign)
                .Include(v => v.Donation)
                    .ThenInclude(d => d!.User)
                .OrderByDescending(v => v.Id)
                .ToListAsync();

            return View(verifications);
        }

        // Menyetujui atau menolak bukti pembayaran
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProsesVerifikasiDonasi(
            int id,
            string status,
            string? catatan)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (status != "Disetujui" && status != "Ditolak")
            {
                TempData["Error"] = "Status verifikasi tidak valid.";
                return RedirectToAction("VerifikasiDonasi");
            }

            var verification = await _context.PaymentVerifications
                .Include(v => v.Donation)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (verification == null || verification.Donation == null)
            {
                TempData["Error"] =
                    "Data bukti pembayaran tidak ditemukan.";

                return RedirectToAction("VerifikasiDonasi");
            }

            if (verification.VerificationStatus != "Menunggu")
            {
                TempData["Error"] =
                    "Bukti pembayaran ini sudah pernah diverifikasi.";

                return RedirectToAction("VerifikasiDonasi");
            }

            int adminId =
                HttpContext.Session.GetInt32("UserId") ?? 0;

            verification.VerificationStatus = status;
            verification.VerificationNotes = catatan;
            verification.VerifiedBy = adminId;
            verification.VerificationDate = System.DateTime.Now;

            if (status == "Disetujui")
            {
                verification.Donation.DonationStatus = "Terverifikasi";
            }
            else
            {
                verification.Donation.DonationStatus = "Ditolak";
            }

            await _context.SaveChangesAsync();

            await _authService.LogActivityAsync(
                adminId,
                "VerifyDonation",
                $"Bukti pembayaran donasi ID {verification.DonationId} diproses dengan status {status}"
            );

            TempData["Success"] =
                status == "Disetujui"
                ? "Bukti pembayaran berhasil disetujui."
                : "Bukti pembayaran berhasil ditolak.";

            return RedirectToAction("VerifikasiDonasi");
        }

        // Riwayat aktivitas Admin
        public async Task<IActionResult> ActivityLogs()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var logs = await _context.ActivityLogs
                .Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            return View(logs);
        }
    }
}
