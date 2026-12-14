
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Donacare.Data;
using Donacare.Abstractions.PBO;
using Donacare.Factories;
using Donacare.Exceptions;
using Donacare.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Donacare.Controllers
{
    public class StudentController : Controller
    {
        private readonly DonacareContext _context;
        private readonly IDonationService _donationService;
        private readonly IWebHostEnvironment _environment;

        public StudentController(
            DonacareContext context,
            IDonationService donationService,
            IWebHostEnvironment environment)
        {
            _context = context;
            _donationService = donationService;
            _environment = environment;
        }

        // Memeriksa hak akses mahasiswa
        private bool IsMahasiswa()
        {
            return HttpContext.Session.GetString("Role") == "Mahasiswa"
                && HttpContext.Session.GetInt32("UserId") != null;
        }

        // Dashboard mahasiswa
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            if (!IsMahasiswa())
                return RedirectToAction("Login", "Account");

            var campaigns = await _context.Campaigns
                .Where(c => c.CampaignStatus == "Aktif")
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(campaigns);
        }

        // Detail kampanye
        [HttpGet]
        public async Task<IActionResult> DetailKampanye(int id)
        {
            if (!IsMahasiswa())
                return RedirectToAction("Login", "Account");

            var campaign = await _context.Campaigns
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.CampaignStatus == "Aktif");

            if (campaign == null)
                return NotFound();

            return View(campaign);
        }

        // Menampilkan form donasi
        [HttpGet]
        public async Task<IActionResult> FormDonasi(int id)
        {
            if (!IsMahasiswa())
                return RedirectToAction("Login", "Account");

            var campaign = await _context.Campaigns
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.CampaignStatus == "Aktif");

            if (campaign == null)
                return NotFound();

            return View(campaign);
        }

        // Riwayat donasi beserta status verifikasi
        [HttpGet]
        public async Task<IActionResult> RiwayatDonasi()
        {
            if (!IsMahasiswa())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId")!.Value;

            var donations = await _donationService
                .GetRiwayatDonasiAsync(userId);

            var donationIds = donations.Select(d => d.Id).ToList();

            var verificationStatuses = await _context.PaymentVerifications
                .Where(v => donationIds.Contains(v.DonationId))
                .ToDictionaryAsync(
                    v => v.DonationId,
                    v => v.VerificationStatus
                );

            ViewBag.VerificationStatuses = verificationStatuses;

            return View(donations);
        }

        // Memproses transaksi donasi
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProsesDonasi(
            int CampaignId,
            decimal Amount,
            string PaymentMethod)
        {
            if (!IsMahasiswa())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            try
            {
                var donation = DonationFactory.CreateDonation(
                    CampaignId,
                    userId,
                    Amount,
                    PaymentMethod
                );

                await _donationService.SimpanDonasiAsync(donation);

                TempData["Success"] =
                    "Transaksi donasi berhasil dibuat. Silakan unggah bukti pembayaran.";

                return RedirectToAction(
                    "UploadBukti",
                    new { donationId = donation.Id }
                );
            }
            catch (InvalidDonationException ex)
            {
                TempData["Error"] = ex.Message;

                return RedirectToAction(
                    "DetailKampanye",
                    new { id = CampaignId }
                );
            }
            catch (ArgumentException ex)
            {
                TempData["Error"] = ex.Message;

                return RedirectToAction(
                    "FormDonasi",
                    new { id = CampaignId }
                );
            }
        }

        // Menampilkan halaman upload bukti pembayaran
        [HttpGet]
        public async Task<IActionResult> UploadBukti(int donationId)
        {
            if (!IsMahasiswa())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var donation = await _context.Donations
                .FirstOrDefaultAsync(d =>
                    d.Id == donationId &&
                    d.UserId == userId);

            if (donation == null)
                return NotFound();

            ViewBag.DonationId = donationId;

            return View();
        }

        // Memproses upload bukti pembayaran
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadBukti(
            int donationId,
            IFormFile file)
        {
            if (!IsMahasiswa())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var donation = await _context.Donations
                .FirstOrDefaultAsync(d =>
                    d.Id == donationId &&
                    d.UserId == userId);

            if (donation == null)
                return NotFound();

            ViewBag.DonationId = donationId;

            if (donation.DonationStatus != "Menunggu")
            {
                TempData["Error"] =
                    "Transaksi ini tidak dapat menerima bukti pembayaran.";

                return RedirectToAction("RiwayatDonasi");
            }

            if (file == null || file.Length == 0)
            {
                ViewBag.Error = "Silakan pilih file bukti pembayaran.";
                return View();
            }

            if (file.Length > 2 * 1024 * 1024)
            {
                ViewBag.Error = "Ukuran file maksimal 2 MB.";
                return View();
            }

            string extension =
                Path.GetExtension(file.FileName).ToLowerInvariant();

            string[] allowedExtensions =
            {
                ".jpg", ".jpeg", ".png", ".pdf"
            };

            if (!allowedExtensions.Contains(extension))
            {
                ViewBag.Error =
                    "Format file harus JPG, JPEG, PNG, atau PDF.";

                return View();
            }

            bool alreadyUploaded = await _context.PaymentVerifications
                .AnyAsync(v => v.DonationId == donationId);

            if (alreadyUploaded)
            {
                TempData["Error"] =
                    "Bukti pembayaran untuk transaksi ini sudah pernah diunggah.";

                return RedirectToAction("RiwayatDonasi");
            }

            string webRoot = _environment.WebRootPath
                ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

            string folderPath = Path.Combine(
                webRoot,
                "uploads",
                "payment-proofs"
            );

            Directory.CreateDirectory(folderPath);

            string fileName =
                Guid.NewGuid().ToString("N") + extension;

            string filePath = Path.Combine(folderPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            try
            {
                var verification = new PaymentVerification
                {
                    DonationId = donationId,
                    PaymentProof = "/uploads/payment-proofs/" + fileName,
                    VerificationStatus = "Menunggu",
                    VerifiedBy = null,
                    VerificationDate = null,
                    VerificationNotes = null
                };

                await _context.PaymentVerifications.AddAsync(verification);
                await _context.SaveChangesAsync();
            }
            catch
            {
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                throw;
            }

            TempData["Success"] =
                "Bukti pembayaran berhasil diunggah dan menunggu verifikasi Admin.";

            return RedirectToAction("RiwayatDonasi");
        }
    }
}
