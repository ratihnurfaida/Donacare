
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Donacare.Data;
using Donacare.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Donacare.Controllers
{
    public class OrganizerController : Controller
    {
        private readonly DonacareContext _context;
        private readonly IWebHostEnvironment _environment;

        // Constructor
        public OrganizerController(
            DonacareContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // Memeriksa hak akses Penyelenggara
        private bool IsOrganizer()
        {
            return HttpContext.Session.GetString("Role")
                   == "Penyelenggara";
        }

        // ==========================================
        // 1. DASHBOARD PENYELENGGARA
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            // Mengambil organisasi milik pengguna
            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            // Menampilkan status organisasi
            ViewBag.OrgStatus = organization?.VerificationStatus
                                ?? "Belum terdaftar";

            // Menghitung jumlah kampanye
            ViewBag.Campaigns = organization == null
                ? 0
                : await _context.Campaigns.CountAsync(
                    c => c.OrganizationId == organization.Id
                );

            return View(organization);
        }

        // ==========================================
        // 2. MENAMPILKAN FORM PENDAFTARAN ORGANISASI
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> RegisterOrganization()
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            // Memeriksa apakah pengguna sudah mendaftar
            bool alreadyRegistered = await _context.Organizations
                .AnyAsync(o => o.UserId == userId);

            if (alreadyRegistered)
            {
                TempData["Error"] =
                    "Kamu sudah mendaftarkan organisasi.";

                return RedirectToAction("Index");
            }

            return View();
        }

        // ==========================================
        // 3. MENYIMPAN PENDAFTARAN ORGANISASI
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterOrganization(
            string organizationName,
            string organizationType,
            string description,
            IFormFile document)
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            // Memeriksa pendaftaran ganda
            bool alreadyRegistered = await _context.Organizations
                .AnyAsync(o => o.UserId == userId);

            if (alreadyRegistered)
            {
                TempData["Error"] =
                    "Kamu sudah mendaftarkan organisasi.";

                return RedirectToAction("Index");
            }

            // --------------------------------------
            // Validasi data organisasi
            // --------------------------------------

            if (string.IsNullOrWhiteSpace(organizationName))
            {
                ModelState.AddModelError(
                    "organizationName",
                    "Nama organisasi wajib diisi."
                );
            }

            if (string.IsNullOrWhiteSpace(organizationType))
            {
                ModelState.AddModelError(
                    "organizationType",
                    "Jenis organisasi wajib dipilih."
                );
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                ModelState.AddModelError(
                    "description",
                    "Deskripsi organisasi wajib diisi."
                );
            }

            // --------------------------------------
            // Validasi dokumen
            // --------------------------------------

            string[] allowedExtensions =
            {
                ".pdf",
                ".jpg",
                ".jpeg",
                ".png"
            };

            string extension = document == null
                ? string.Empty
                : Path.GetExtension(document.FileName).ToLowerInvariant();

            if (document == null || document.Length == 0)
            {
                ModelState.AddModelError(
                    "document",
                    "Dokumen pendukung wajib diunggah."
                );
            }
            else if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(
                    "document",
                    "Format dokumen harus PDF, JPG, JPEG, atau PNG."
                );
            }
            else if (document.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(
                    "document",
                    "Ukuran dokumen maksimal 5 MB."
                );
            }

            // Jika validasi gagal, kembali ke formulir
            if (!ModelState.IsValid)
            {
                return View();
            }

            // --------------------------------------
            // Menyimpan file dokumen
            // --------------------------------------

            string uploadFolder = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "organizations"
            );

            Directory.CreateDirectory(uploadFolder);

            // Membuat nama file unik
            string fileName = Guid.NewGuid().ToString("N")
                + extension;

            string filePath = Path.Combine(
                uploadFolder,
                fileName
            );

            try
            {
                using (var stream = new FileStream(
                    filePath,
                    FileMode.Create))
                {
                    await document.CopyToAsync(stream);
                }

                // --------------------------------------
                // Menyimpan data ke database
                // --------------------------------------

                var organization = new Organization
                {
                    UserId = userId,
                    OrganizationName = organizationName.Trim(),
                    OrganizationType = organizationType,
                    Description = description.Trim(),
                    DocumentPath = "/uploads/organizations/" + fileName,
                    VerificationStatus = "Menunggu",
                    CreatedAt = DateTime.Now
                };

                _context.Organizations.Add(organization);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Pendaftaran organisasi berhasil dikirim. " +
                    "Silakan menunggu verifikasi Admin.";

                return RedirectToAction("Index");
            }
            catch
            {
                // Menghapus file jika penyimpanan database gagal
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                ModelState.AddModelError(
                    "",
                    "Terjadi kesalahan saat menyimpan pendaftaran organisasi."
                );

                return View();
            }
        }


        // ==========================================
        // 4. MENAMPILKAN FORM PENGAJUAN KAMPANYE
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> CreateCampaign()
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            // Memeriksa organisasi milik Penyelenggara
            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
            {
                TempData["Error"] =
                    "Silakan daftarkan organisasi terlebih dahulu.";

                return RedirectToAction("Index");
            }

            // Hanya organisasi yang disetujui dapat mengajukan kampanye
            if (organization.VerificationStatus != "Disetujui")
            {
                TempData["Error"] =
                    "Organisasi kamu belum disetujui oleh Admin.";

                return RedirectToAction("Index");
            }

            return View();
        }


        // ==========================================
        // 5. MENYIMPAN PENGAJUAN KAMPANYE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCampaign(
            string title,
            string description,
            decimal targetAmount,
            DateTime startDate,
            DateTime endDate,
            IFormFile supportingDocument)
        {
            if (!IsOrganizer())
            {
                return RedirectToAction("Login", "Account");
            }

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            // Memeriksa organisasi milik Penyelenggara
            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null ||
                organization.VerificationStatus != "Disetujui")
            {
                TempData["Error"] =
                    "Organisasi belum disetujui. Pengajuan kampanye tidak dapat dilakukan.";

                return RedirectToAction("Index");
            }

            // Validasi judul
            if (string.IsNullOrWhiteSpace(title))
            {
                ModelState.AddModelError(
                    "title",
                    "Judul kampanye wajib diisi."
                );
            }

            // Validasi deskripsi
            if (string.IsNullOrWhiteSpace(description))
            {
                ModelState.AddModelError(
                    "description",
                    "Deskripsi kampanye wajib diisi."
                );
            }

            // Validasi target dana
            if (targetAmount <= 0)
            {
                ModelState.AddModelError(
                    "targetAmount",
                    "Target dana harus lebih dari 0."
                );
            }

            // Validasi periode kampanye
            if (endDate.Date < startDate.Date)
            {
                ModelState.AddModelError(
                    "endDate",
                    "Tanggal selesai tidak boleh lebih awal dari tanggal mulai."
                );
            }

            if (!ModelState.IsValid)
            {
                return View();
            }


            string uploadFolder = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "campaigns");

            Directory.CreateDirectory(uploadFolder);

            string extension = Path.GetExtension(
                supportingDocument.FileName).ToLowerInvariant();

            string fileName = Guid.NewGuid().ToString("N") + extension;

            string filePath = Path.Combine(
                uploadFolder,
                fileName);

            // Menyimpan file ke folder uploads/campaigns
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await supportingDocument.CopyToAsync(stream);
            }


            // Membuat objek kampanye
            var campaign = new Campaign
            {
                OrganizationId = organization.Id,
                Title = title.Trim(),
                Description = description.Trim(),
                SupportingDocument = "/uploads/campaigns/" + fileName,
                TargetAmount = targetAmount,
                StartDate = startDate,
                EndDate = endDate,
                CampaignStatus = "Menunggu",
                CreatedAt = DateTime.Now
            };

            // Menyimpan ke database
            _context.Campaigns.Add(campaign);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Pengajuan kampanye berhasil dikirim dan sedang menunggu verifikasi Admin.";

            return RedirectToAction("Index");
        }


        // ==========================================
        // 6. MENAMPILKAN DAFTAR KAMPANYE SAYA
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> MyCampaigns()
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
            {
                TempData["Error"] =
                    "Organisasi belum terdaftar.";

                return RedirectToAction("Index");
            }

            var campaigns = await _context.Campaigns
                .Where(c => c.OrganizationId == organization.Id)
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(campaigns);
        }


        // ==========================================
        // 7. MENAMPILKAN FORM EDIT KAMPANYE
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> EditCampaign(int id)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            // Mengambil kampanye milik organisasi sendiri
            var campaign = await _context.Campaigns
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.OrganizationId == organization.Id);

            if (campaign == null)
            {
                TempData["Error"] = "Kampanye tidak ditemukan.";
                return RedirectToAction("MyCampaigns");
            }

            // Kampanye Aktif tidak boleh diedit
            if (campaign.CampaignStatus != "Menunggu" &&
                campaign.CampaignStatus != "Ditolak")
            {
                TempData["Error"] =
                    "Kampanye dengan status tersebut tidak dapat diedit.";

                return RedirectToAction("MyCampaigns");
            }

            return View(campaign);
        }


        // ==========================================
        // 8. MENYIMPAN PERUBAHAN KAMPANYE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCampaign(
            int id,
            string title,
            string description,
            decimal targetAmount,
            DateTime startDate,
            DateTime endDate,
            IFormFile? supportingDocument)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            // Memastikan kampanye milik penyelenggara yang login
            var campaign = await _context.Campaigns
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.OrganizationId == organization.Id);

            if (campaign == null)
            {
                TempData["Error"] = "Kampanye tidak ditemukan.";
                return RedirectToAction("MyCampaigns");
            }

            // Memeriksa status kampanye
            if (campaign.CampaignStatus != "Menunggu" &&
                campaign.CampaignStatus != "Ditolak")
            {
                TempData["Error"] =
                    "Kampanye dengan status tersebut tidak dapat diedit.";

                return RedirectToAction("MyCampaigns");
            }

            // Validasi data
            if (string.IsNullOrWhiteSpace(title))
                ModelState.AddModelError("title", "Judul kampanye wajib diisi.");

            if (string.IsNullOrWhiteSpace(description))
                ModelState.AddModelError("description", "Deskripsi kampanye wajib diisi.");

            if (targetAmount <= 0)
                ModelState.AddModelError("targetAmount", "Target dana harus lebih dari 0.");

            if (endDate.Date < startDate.Date)
                ModelState.AddModelError(
                    "endDate",
                    "Tanggal selesai tidak boleh lebih awal dari tanggal mulai.");

            // Validasi dokumen baru jika pengguna memilih file
            string extension = string.Empty;

            if (supportingDocument != null && supportingDocument.Length > 0)
            {
                extension = Path.GetExtension(supportingDocument.FileName)
                    .ToLowerInvariant();

                string[] allowedExtensions = { ".pdf", ".png" };

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "supportingDocument",
                        "Dokumen harus berformat PDF atau PNG.");
                }
                else if (supportingDocument.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "supportingDocument",
                        "Ukuran dokumen maksimal 5 MB.");
                }
            }

            if (!ModelState.IsValid)
                return View(campaign);

            string newFilePath = null;
            string oldDocumentPath = campaign.SupportingDocument;

            try
            {
                // Upload dokumen baru jika ada
                if (supportingDocument != null &&
                    supportingDocument.Length > 0)
                {
                    string uploadFolder = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "campaigns");

                    Directory.CreateDirectory(uploadFolder);

                    string fileName =
                        Guid.NewGuid().ToString("N") + extension;

                    newFilePath = Path.Combine(uploadFolder, fileName);

                    using (var stream = new FileStream(
                        newFilePath,
                        FileMode.Create))
                    {
                        await supportingDocument.CopyToAsync(stream);
                    }

                    campaign.SupportingDocument =
                        "/uploads/campaigns/" + fileName;
                }

                // Memperbarui data kampanye
                campaign.Title = title.Trim();
                campaign.Description = description.Trim();
                campaign.TargetAmount = targetAmount;
                campaign.StartDate = startDate;
                campaign.EndDate = endDate;

                // Kampanye yang ditolak diajukan kembali untuk verifikasi
                if (campaign.CampaignStatus == "Ditolak")
                    campaign.CampaignStatus = "Menunggu";

                await _context.SaveChangesAsync();

                // Menghapus dokumen lama setelah data berhasil disimpan
                if (!string.IsNullOrEmpty(newFilePath) &&
                    !string.IsNullOrEmpty(oldDocumentPath))
                {
                    string oldFileName = Path.GetFileName(oldDocumentPath);

                    string oldFilePath = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "campaigns",
                        oldFileName);

                    if (System.IO.File.Exists(oldFilePath))
                        System.IO.File.Delete(oldFilePath);
                }

                TempData["Success"] =
                    "Kampanye berhasil diperbarui.";

                return RedirectToAction("MyCampaigns");
            }
            catch
            {
                // Menghapus file baru jika proses penyimpanan gagal
                if (!string.IsNullOrEmpty(newFilePath) &&
                    System.IO.File.Exists(newFilePath))
                {
                    System.IO.File.Delete(newFilePath);
                }

                ModelState.AddModelError(
                    "",
                    "Terjadi kesalahan saat memperbarui kampanye.");

                return View(campaign);
            }
        }


        // ==========================================
        // 9. MENGHAPUS KAMPANYE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCampaign(int id)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            var campaign = await _context.Campaigns
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.OrganizationId == organization.Id);

            if (campaign == null)
            {
                TempData["Error"] = "Kampanye tidak ditemukan.";
                return RedirectToAction("MyCampaigns");
            }

            if (campaign.CampaignStatus != "Menunggu" &&
                campaign.CampaignStatus != "Ditolak")
            {
                TempData["Error"] =
                    "Kampanye aktif tidak dapat dihapus.";

                return RedirectToAction("MyCampaigns");
            }

            try
            {
                // Menghapus dokumen pendukung
                if (!string.IsNullOrEmpty(campaign.SupportingDocument))
                {
                    string fileName =
                        Path.GetFileName(campaign.SupportingDocument);

                    string filePath = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "campaigns",
                        fileName);

                    if (System.IO.File.Exists(filePath))
                        System.IO.File.Delete(filePath);
                }

                _context.Campaigns.Remove(campaign);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Kampanye berhasil dihapus.";
            }
            catch
            {
                TempData["Error"] =
                    "Terjadi kesalahan saat menghapus kampanye.";
            }

            return RedirectToAction("MyCampaigns");
        }


        // ==========================================
        // 10. MENAMPILKAN FORM TAMBAH PENERIMA
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> CreateRecipient(int campaignId)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            var campaign = await _context.Campaigns
                .FirstOrDefaultAsync(c =>
                    c.Id == campaignId &&
                    c.OrganizationId == organization.Id);

            if (campaign == null)
            {
                TempData["Error"] = "Kampanye tidak ditemukan.";
                return RedirectToAction("MyCampaigns");
            }

            if (campaign.CampaignStatus != "Aktif")
            {
                TempData["Error"] =
                    "Penerima hanya dapat ditambahkan pada kampanye yang aktif.";

                return RedirectToAction("MyCampaigns");
            }

            ViewBag.CampaignId = campaign.Id;
            ViewBag.CampaignTitle = campaign.Title;

            return View();
        }


        // ==========================================
        // 11. MENYIMPAN DATA PENERIMA
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRecipient(
            int campaignId,
            string recipientName,
            string recipientType,
            string description,
            IFormFile supportingDocument)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            var campaign = await _context.Campaigns
                .FirstOrDefaultAsync(c =>
                    c.Id == campaignId &&
                    c.OrganizationId == organization.Id);

            if (campaign == null ||
                campaign.CampaignStatus != "Aktif")
            {
                TempData["Error"] =
                    "Kampanye tidak ditemukan atau belum aktif.";

                return RedirectToAction("MyCampaigns");
            }

            if (string.IsNullOrWhiteSpace(recipientName))
                ModelState.AddModelError(
                    "recipientName", "Nama penerima wajib diisi.");

            if (string.IsNullOrWhiteSpace(recipientType))
                ModelState.AddModelError(
                    "recipientType", "Jenis penerima wajib diisi.");

            if (!ModelState.IsValid)
            {
                ViewBag.CampaignId = campaign.Id;
                ViewBag.CampaignTitle = campaign.Title;
                return View();
            }

            string? documentPath = null;
            string? filePath = null;

            if (supportingDocument != null &&
                supportingDocument.Length > 0)
            {
                string extension = Path.GetExtension(
                    supportingDocument.FileName).ToLowerInvariant();

                if (extension != ".pdf" && extension != ".png")
                {
                    ModelState.AddModelError(
                        "supportingDocument",
                        "Dokumen harus PDF atau PNG.");
                }
                else if (supportingDocument.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "supportingDocument",
                        "Ukuran dokumen maksimal 5 MB.");
                }

                if (!ModelState.IsValid)
                {
                    ViewBag.CampaignId = campaign.Id;
                    ViewBag.CampaignTitle = campaign.Title;
                    return View();
                }

                string folder = Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "recipients");

                Directory.CreateDirectory(folder);

                string fileName =
                    Guid.NewGuid().ToString("N") + extension;

                filePath = Path.Combine(folder, fileName);
                documentPath = "/uploads/recipients/" + fileName;
            }

            try
            {
                if (supportingDocument != null &&
                    supportingDocument.Length > 0)
                {
                    using (var stream = new FileStream(
                        filePath!, FileMode.Create))
                    {
                        await supportingDocument.CopyToAsync(stream);
                    }
                }

                var recipient = new PenerimaDonasi
                {
                    CampaignId = campaign.Id,
                    RecipientName = recipientName.Trim(),
                    RecipientType = recipientType.Trim(),
                    Description = description?.Trim(),
                    SupportingDocument = documentPath,
                    VerificationStatus = "Menunggu"
                };

                _context.Recipients.Add(recipient);
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Data penerima berhasil ditambahkan dan menunggu verifikasi Admin.";

                return RedirectToAction(
                    "MyRecipients",
                    new { campaignId = campaign.Id });
            }
            catch
            {
                if (filePath != null && System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                ModelState.AddModelError(
                    "",
                    "Terjadi kesalahan saat menyimpan data penerima.");

                ViewBag.CampaignId = campaign.Id;
                ViewBag.CampaignTitle = campaign.Title;

                return View();
            }
        }


        // ==========================================
        // 12. EDIT PENERIMA DONASI
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> MyRecipients(int campaignId)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            // Memastikan kampanye milik organisasi sendiri
            var campaign = await _context.Campaigns
                .FirstOrDefaultAsync(c =>
                    c.Id == campaignId &&
                    c.OrganizationId == organization.Id);

            if (campaign == null)
            {
                TempData["Error"] = "Kampanye tidak ditemukan.";
                return RedirectToAction("MyCampaigns");
            }

            var recipients = await _context.Recipients
                .Where(r => r.CampaignId == campaignId)
                .OrderByDescending(r => r.Id)
                .ToListAsync();

            ViewBag.CampaignId = campaign.Id;
            ViewBag.CampaignTitle = campaign.Title;

            return View(recipients);
        }

        // ==========================================
        // 13. MENYIMPAN PERUBAHAN PENERIMA
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> EditRecipient(int id)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            var recipient = await _context.Recipients
                .Include(r => r.Campaign)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Campaign!.OrganizationId == organization.Id);

            if (recipient == null)
            {
                TempData["Error"] = "Data penerima tidak ditemukan.";
                return RedirectToAction("MyCampaigns");
            }

            if (recipient.VerificationStatus != "Menunggu" &&
                recipient.VerificationStatus != "Ditolak")
            {
                TempData["Error"] =
                    "Penerima yang sudah disetujui tidak dapat diedit.";

                return RedirectToAction(
                    "MyRecipients",
                    new { campaignId = recipient.CampaignId });
            }

            ViewBag.CampaignTitle = recipient.Campaign?.Title;

            return View(recipient);
        }

        // ==========================================
        // 14. MENYIMPAN PERUBAHAN PENERIMA
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRecipient(
            int id,
            string recipientName,
            string recipientType,
            string description,
            IFormFile? supportingDocument)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            var recipient = await _context.Recipients
                .Include(r => r.Campaign)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Campaign!.OrganizationId == organization.Id);

            if (recipient == null)
            {
                TempData["Error"] = "Data penerima tidak ditemukan.";
                return RedirectToAction("MyCampaigns");
            }

            if (recipient.VerificationStatus != "Menunggu" &&
                recipient.VerificationStatus != "Ditolak")
            {
                TempData["Error"] =
                    "Penerima yang sudah disetujui tidak dapat diedit.";

                return RedirectToAction(
                    "MyRecipients",
                    new { campaignId = recipient.CampaignId });
            }

            if (string.IsNullOrWhiteSpace(recipientName))
                ModelState.AddModelError(
                    "recipientName", "Nama penerima wajib diisi.");

            if (string.IsNullOrWhiteSpace(recipientType))
                ModelState.AddModelError(
                    "recipientType", "Jenis penerima wajib diisi.");

            string extension = string.Empty;

            if (supportingDocument != null &&
                supportingDocument.Length > 0)
            {
                extension = Path.GetExtension(
                    supportingDocument.FileName).ToLowerInvariant();

                if (extension != ".pdf" && extension != ".png")
                    ModelState.AddModelError(
                        "supportingDocument",
                        "Dokumen harus PDF atau PNG.");

                if (supportingDocument.Length > 5 * 1024 * 1024)
                    ModelState.AddModelError(
                        "supportingDocument",
                        "Ukuran dokumen maksimal 5 MB.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CampaignTitle = recipient.Campaign?.Title;
                return View(recipient);
            }

            string? newFilePath = null;
            string? oldDocumentPath = recipient.SupportingDocument;

            try
            {
                if (supportingDocument != null &&
                    supportingDocument.Length > 0)
                {
                    string folder = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "recipients");

                    Directory.CreateDirectory(folder);

                    string fileName =
                        Guid.NewGuid().ToString("N") + extension;

                    newFilePath = Path.Combine(folder, fileName);

                    using (var stream = new FileStream(
                        newFilePath, FileMode.Create))
                    {
                        await supportingDocument.CopyToAsync(stream);
                    }

                    recipient.SupportingDocument =
                        "/uploads/recipients/" + fileName;
                }

                recipient.RecipientName = recipientName.Trim();
                recipient.RecipientType = recipientType.Trim();
                recipient.Description = description?.Trim();

                // Jika sebelumnya ditolak, kirim kembali untuk verifikasi
                if (recipient.VerificationStatus == "Ditolak")
                {
                    recipient.VerificationStatus = "Menunggu";
                    recipient.VerifiedBy = null;
                    recipient.VerificationNotes = null;
                }

                await _context.SaveChangesAsync();

                // Hapus dokumen lama setelah penyimpanan berhasil
                if (newFilePath != null &&
                    !string.IsNullOrEmpty(oldDocumentPath))
                {
                    string oldFilePath = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "recipients",
                        Path.GetFileName(oldDocumentPath));

                    if (System.IO.File.Exists(oldFilePath))
                        System.IO.File.Delete(oldFilePath);
                }

                TempData["Success"] =
                    "Data penerima berhasil diperbarui.";

                return RedirectToAction(
                    "MyRecipients",
                    new { campaignId = recipient.CampaignId });
            }
            catch
            {
                if (newFilePath != null &&
                    System.IO.File.Exists(newFilePath))
                {
                    System.IO.File.Delete(newFilePath);
                }

                ModelState.AddModelError(
                    "",
                    "Terjadi kesalahan saat memperbarui data penerima.");

                ViewBag.CampaignTitle = recipient.Campaign?.Title;
                return View(recipient);
            }
        }


        // ==========================================
        // 15. MENGHAPUS DATA PENERIMA DONASI
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRecipient(int id)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);

            if (organization == null)
                return RedirectToAction("Index");

            var recipient = await _context.Recipients
                .Include(r => r.Campaign)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Campaign!.OrganizationId == organization.Id);

            if (recipient == null)
            {
                TempData["Error"] = "Data penerima tidak ditemukan.";
                return RedirectToAction("MyCampaigns");
            }

            if (recipient.VerificationStatus != "Menunggu" &&
                recipient.VerificationStatus != "Ditolak")
            {
                TempData["Error"] =
                    "Penerima yang sudah disetujui tidak dapat dihapus.";

                return RedirectToAction(
                    "MyRecipients",
                    new { campaignId = recipient.CampaignId });
            }

            int campaignId = recipient.CampaignId;

            try
            {
                // Menghapus dokumen pendukung
                if (!string.IsNullOrEmpty(recipient.SupportingDocument))
                {
                    string filePath = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "recipients",
                        Path.GetFileName(recipient.SupportingDocument));

                    if (System.IO.File.Exists(filePath))
                        System.IO.File.Delete(filePath);
                }

                _context.Recipients.Remove(recipient);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Data penerima berhasil dihapus.";
            }
            catch
            {
                TempData["Error"] =
                    "Terjadi kesalahan saat menghapus data penerima.";
            }

            return RedirectToAction(
                "MyRecipients",
                new { campaignId = campaignId });
        }

    }
}
