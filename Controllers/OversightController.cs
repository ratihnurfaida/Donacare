using System.Globalization;
using System.Text;
using Donacare.Abstraction;
using Donacare.Data;
using Donacare.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Donacare.Controllers
{
    public class OversightController : Controller
    {
        private readonly DonacareContext _context;
        private readonly IAuthService _authService;
        private readonly IWebHostEnvironment _environment;

        public OversightController(
            DonacareContext context,
            IAuthService authService,
            IWebHostEnvironment environment)
        {
            _context = context;
            _authService = authService;
            _environment = environment;
        }

        private bool IsAdmin() => HttpContext.Session.GetString("Role") == "Admin";
        private bool IsOrganizer() => HttpContext.Session.GetString("Role") == "Penyelenggara";
        private bool IsStudent() => HttpContext.Session.GetString("Role") == "Mahasiswa";

        [HttpGet]
        public async Task<IActionResult> MyDistributions()
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;
            var distributions = await _context.Distributions
                .Include(d => d.Campaign)
                .Include(d => d.Recipient)
                .Where(d => d.RequestedBy == userId)
                .OrderByDescending(d => d.RequestedAt)
                .ToListAsync();

            var organization = await _context.Organizations
                .FirstOrDefaultAsync(o => o.UserId == userId);
            ViewBag.Campaigns = organization == null
                ? new List<Campaign>()
                : await _context.Campaigns
                    .Where(c => c.OrganizationId == organization.Id && c.CampaignStatus == "Aktif")
                    .OrderBy(c => c.Title)
                    .ToListAsync();
            ViewBag.Recipients = organization == null
                ? new List<PenerimaDonasi>()
                : await _context.Recipients
                    .Include(r => r.Campaign)
                    .Where(r => r.Campaign != null && r.Campaign.OrganizationId == organization.Id && r.VerificationStatus == "Disetujui")
                    .OrderBy(r => r.RecipientName)
                    .ToListAsync();

            return View(distributions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestDistribution(int campaignId, int? recipientId, decimal amount, string purpose)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;
            var campaign = await _context.Campaigns
                .Include(c => c.Organization)
                .FirstOrDefaultAsync(c => c.Id == campaignId && c.Organization != null && c.Organization.UserId == userId);

            if (campaign == null || campaign.CampaignStatus != "Aktif")
            {
                TempData["Error"] = "Kampanye tidak ditemukan atau tidak aktif.";
                return RedirectToAction(nameof(MyDistributions));
            }

            if (amount <= 0 || string.IsNullOrWhiteSpace(purpose) || purpose.Trim().Length > 1000)
            {
                TempData["Error"] = "Jumlah harus lebih dari nol dan tujuan wajib diisi (maksimal 1.000 karakter).";
                return RedirectToAction(nameof(MyDistributions));
            }

            if (recipientId.HasValue && !await _context.Recipients.AnyAsync(r =>
                    r.Id == recipientId.Value && r.CampaignId == campaignId && r.VerificationStatus == "Disetujui"))
            {
                TempData["Error"] = "Penerima tidak valid atau belum diverifikasi.";
                return RedirectToAction(nameof(MyDistributions));
            }

            decimal collected = await _context.Donations
                .Where(d => d.CampaignId == campaignId && d.DonationStatus == "Terverifikasi")
                .SumAsync(d => (decimal?)d.Amount) ?? 0;
            decimal reserved = await _context.Distributions
                .Where(d => d.CampaignId == campaignId && d.ApprovalStatus != "Ditolak")
                .SumAsync(d => (decimal?)d.Amount) ?? 0;

            if (amount > collected - reserved)
            {
                TempData["Error"] = $"Saldo tersedia tidak mencukupi. Saldo yang belum diajukan: {Math.Max(0, collected - reserved):N0}.";
                return RedirectToAction(nameof(MyDistributions));
            }

            _context.Distributions.Add(new Distribution
            {
                CampaignId = campaignId,
                RecipientId = recipientId,
                RequestedBy = userId,
                Amount = decimal.Round(amount, 2),
                Purpose = purpose.Trim(),
                ApprovalStatus = "Menunggu",
                ProofVerificationStatus = "BelumDiunggah",
                RequestedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
            await _authService.LogActivityAsync(userId, "RequestDistribution", $"Mengajukan penyaluran Rp{amount:N0} untuk kampanye '{campaign.Title}'.");
            TempData["Success"] = "Pengajuan penyaluran berhasil dikirim ke Admin.";
            return RedirectToAction(nameof(MyDistributions));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadDistributionProof(int id, IFormFile proof)
        {
            if (!IsOrganizer())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;
            var distribution = await _context.Distributions
                .Include(d => d.Campaign)
                .FirstOrDefaultAsync(d => d.Id == id && d.RequestedBy == userId);

            if (distribution == null)
                return NotFound();

            if (distribution.ApprovalStatus != "Disetujui" || distribution.ProofVerificationStatus == "Disetujui")
            {
                TempData["Error"] = "Bukti hanya dapat diunggah untuk pengajuan yang disetujui dan belum terverifikasi.";
                return RedirectToAction(nameof(MyDistributions));
            }

            string extension = Path.GetExtension(proof?.FileName ?? string.Empty).ToLowerInvariant();
            string[] allowedExtensions = { ".pdf", ".jpg", ".jpeg", ".png" };
            if (proof == null || proof.Length == 0 || !allowedExtensions.Contains(extension) || proof.Length > 5 * 1024 * 1024)
            {
                TempData["Error"] = "Bukti wajib berformat PDF, JPG, JPEG, atau PNG dengan ukuran maksimal 5 MB.";
                return RedirectToAction(nameof(MyDistributions));
            }

            string webRoot = _environment.WebRootPath
                ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            string uploadFolder = Path.Combine(webRoot, "uploads", "distributions");
            Directory.CreateDirectory(uploadFolder);
            string fileName = Guid.NewGuid().ToString("N") + extension;
            string filePath = Path.Combine(uploadFolder, fileName);
            await using (var stream = new FileStream(filePath, FileMode.CreateNew))
            {
                await proof.CopyToAsync(stream);
            }

            try
            {
                distribution.ProofPath = "/uploads/distributions/" + fileName;
                distribution.ProofVerificationStatus = "Menunggu";
                distribution.ProofVerifiedBy = null;
                distribution.ProofVerificationNotes = null;
                distribution.ProofUploadedAt = DateTime.Now;
                distribution.ProofVerifiedAt = null;
                await _context.SaveChangesAsync();
            }
            catch
            {
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);
                throw;
            }
            await _authService.LogActivityAsync(userId, "UploadDistributionProof", $"Mengunggah bukti penyaluran ID {id}.");
            TempData["Success"] = "Bukti penyaluran berhasil diunggah untuk diverifikasi.";
            return RedirectToAction(nameof(MyDistributions));
        }

        [HttpGet]
        public async Task<IActionResult> ManageDistributions()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var distributions = await _context.Distributions
                .Include(d => d.Campaign)
                .Include(d => d.Recipient)
                .Include(d => d.Requester)
                .Include(d => d.Approvals)
                    .ThenInclude(a => a.Admin)
                .OrderBy(d => d.ApprovalStatus == "Menunggu" ? 0 : 1)
                .ThenByDescending(d => d.RequestedAt)
                .ToListAsync();
            return View(distributions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DecideDistribution(int id, string status, string? notes)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (status != "Disetujui" && status != "Ditolak")
            {
                TempData["Error"] = "Status persetujuan tidak valid.";
                return RedirectToAction(nameof(ManageDistributions));
            }

            var distribution = await _context.Distributions
                .Include(d => d.Campaign)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (distribution == null)
                return NotFound();
            if (distribution.ApprovalStatus != "Menunggu")
            {
                TempData["Error"] = "Pengajuan ini sudah pernah diproses.";
                return RedirectToAction(nameof(ManageDistributions));
            }

            int adminId = HttpContext.Session.GetInt32("UserId") ?? 0;
            distribution.ApprovalStatus = status;
            _context.DistributionApprovals.Add(new DistributionApproval
            {
                DistributionId = id,
                AdminId = adminId,
                Status = status,
                Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                ProcessedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
            await _authService.LogActivityAsync(adminId, "DecideDistribution", $"Pengajuan penyaluran ID {id} untuk '{distribution.Campaign?.Title}' {status.ToLowerInvariant()}.");
            TempData["Success"] = $"Pengajuan penyaluran berhasil {status.ToLowerInvariant()}.";
            return RedirectToAction(nameof(ManageDistributions));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyDistributionProof(int id, string status, string? notes)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (status != "Disetujui" && status != "Ditolak")
            {
                TempData["Error"] = "Status verifikasi tidak valid.";
                return RedirectToAction(nameof(ManageDistributions));
            }

            var distribution = await _context.Distributions.FindAsync(id);
            if (distribution == null)
                return NotFound();
            if (distribution.ApprovalStatus != "Disetujui" || string.IsNullOrWhiteSpace(distribution.ProofPath) || distribution.ProofVerificationStatus != "Menunggu")
            {
                TempData["Error"] = "Bukti tidak ditemukan atau belum dapat diverifikasi.";
                return RedirectToAction(nameof(ManageDistributions));
            }

            int adminId = HttpContext.Session.GetInt32("UserId") ?? 0;
            distribution.ProofVerificationStatus = status;
            distribution.ProofVerifiedBy = adminId;
            distribution.ProofVerificationNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
            distribution.ProofVerifiedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            await _authService.LogActivityAsync(adminId, "VerifyDistributionProof", $"Bukti penyaluran ID {id} {status.ToLowerInvariant()}.");
            TempData["Success"] = $"Bukti penyaluran berhasil {status.ToLowerInvariant()}.";
            return RedirectToAction(nameof(ManageDistributions));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitComplaint(int campaignId, string complaint)
        {
            if (!IsStudent())
                return RedirectToAction("Login", "Account");

            int userId = HttpContext.Session.GetInt32("UserId") ?? 0;
            if (string.IsNullOrWhiteSpace(complaint) || complaint.Trim().Length > 2000 ||
                !await _context.Campaigns.AnyAsync(c => c.Id == campaignId && c.CampaignStatus == "Aktif"))
            {
                TempData["Error"] = "Kampanye tidak tersedia atau pengaduan tidak valid (maksimal 2.000 karakter).";
                return RedirectToAction("DetailKampanye", "Student", new { id = campaignId });
            }

            _context.CampaignComplaints.Add(new CampaignComplaint
            {
                CampaignId = campaignId,
                ReporterId = userId,
                Complaint = complaint.Trim(),
                Status = "Menunggu",
                CreatedAt = DateTime.Now
            });
            await _context.SaveChangesAsync();
            await _authService.LogActivityAsync(userId, "SubmitCampaignComplaint", $"Mengirim pengaduan untuk kampanye ID {campaignId}.");
            TempData["Success"] = "Pengaduan berhasil dikirim dan akan ditinjau Admin.";
            return RedirectToAction("DetailKampanye", "Student", new { id = campaignId });
        }

        [HttpGet]
        public async Task<IActionResult> Complaints()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            var complaints = await _context.CampaignComplaints
                .Include(c => c.Campaign)
                .Include(c => c.Reporter)
                .OrderBy(c => c.Status == "Menunggu" ? 0 : 1)
                .ThenByDescending(c => c.CreatedAt)
                .ToListAsync();
            return View(complaints);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HandleComplaint(int id, string status, string? resolution)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");

            if (status != "Diproses" && status != "Selesai" && status != "Ditolak")
            {
                TempData["Error"] = "Status pengaduan tidak valid.";
                return RedirectToAction(nameof(Complaints));
            }

            var complaint = await _context.CampaignComplaints.FindAsync(id);
            if (complaint == null)
                return NotFound();
            if (status != "Diproses" && string.IsNullOrWhiteSpace(resolution))
            {
                TempData["Error"] = "Tindak lanjut wajib diisi untuk menyelesaikan atau menolak pengaduan.";
                return RedirectToAction(nameof(Complaints));
            }

            int adminId = HttpContext.Session.GetInt32("UserId") ?? 0;
            complaint.Status = status;
            complaint.HandledBy = adminId;
            complaint.Resolution = string.IsNullOrWhiteSpace(resolution) ? null : resolution.Trim();
            complaint.ResolvedAt = status == "Diproses" ? null : DateTime.Now;
            await _context.SaveChangesAsync();
            await _authService.LogActivityAsync(adminId, "HandleCampaignComplaint", $"Pengaduan kampanye ID {id} diperbarui menjadi {status}.");
            TempData["Success"] = "Status pengaduan berhasil diperbarui.";
            return RedirectToAction(nameof(Complaints));
        }

        [HttpGet]
        public async Task<IActionResult> Transparency()
        {
            var campaigns = await _context.Campaigns
                .OrderBy(c => c.Title)
                .ToListAsync();
            var collected = await _context.Donations
                .Where(d => d.DonationStatus == "Terverifikasi")
                .GroupBy(d => d.CampaignId)
                .Select(g => new { CampaignId = g.Key, Amount = g.Sum(d => d.Amount) })
                .ToDictionaryAsync(x => x.CampaignId, x => x.Amount);
            var disbursed = await _context.Distributions
                .Where(d => d.ProofVerificationStatus == "Disetujui")
                .GroupBy(d => d.CampaignId)
                .Select(g => new { CampaignId = g.Key, Amount = g.Sum(d => d.Amount) })
                .ToDictionaryAsync(x => x.CampaignId, x => x.Amount);

            var verifiedDonations = await _context.Donations
                .Where(d => d.DonationStatus == "Terverifikasi")
                .Select(d => new
                {
                    d.CampaignId,
                    DonorName = d.User == null ? null : d.User.Nama,
                    d.Amount,
                    d.DonationDate
                })
                .OrderByDescending(d => d.DonationDate)
                .ToListAsync();

            var report = new TransparencyReportViewModel
            {
                Campaigns = campaigns.Select(c => new CampaignFinancialSummary
                {
                    CampaignId = c.Id,
                    CampaignTitle = c.Title,
                    Collected = collected.GetValueOrDefault(c.Id),
                    Disbursed = disbursed.GetValueOrDefault(c.Id),
                    Donations = verifiedDonations
                        .Where(d => d.CampaignId == c.Id)
                        .Select(d => new TransparencyDonation
                        {
                            DonorInitials = GetDonorInitials(d.DonorName),
                            Amount = d.Amount,
                            DonationDate = d.DonationDate
                        })
                        .ToList()
                }).ToList()
            };
            report.TotalCollected = report.Campaigns.Sum(c => c.Collected);
            report.TotalDisbursed = report.Campaigns.Sum(c => c.Disbursed);
            return View(report);
        }

        private static string GetDonorInitials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "Anonim";

            var initials = name.Trim()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part[0].ToString().ToUpperInvariant());
            return string.Join(".", initials) + ".";
        }

        [HttpGet]
        public async Task<IActionResult> ExportTransparency(string format = "csv")
        {
            var campaigns = await _context.Campaigns
                .OrderBy(c => c.Title)
                .ToListAsync();

            var collected = await _context.Donations
                .Where(d => d.DonationStatus == "Terverifikasi")
                .GroupBy(d => d.CampaignId)
                .Select(g => new { CampaignId = g.Key, Amount = g.Sum(d => d.Amount) })
                .ToDictionaryAsync(x => x.CampaignId, x => x.Amount);
            var disbursed = await _context.Distributions
                .Where(d => d.ProofVerificationStatus == "Disetujui")
                .GroupBy(d => d.CampaignId)
                .Select(g => new { CampaignId = g.Key, Amount = g.Sum(d => d.Amount) })
                .ToDictionaryAsync(x => x.CampaignId, x => x.Amount);

            var report = new StringBuilder();
            bool asText = format.Equals("txt", StringComparison.OrdinalIgnoreCase);
            if (asText)
            {
                report.AppendLine("LAPORAN TRANSPARANSI DONACARE");
                report.AppendLine("Dibuat: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
                report.AppendLine();
                foreach (var campaign in campaigns)
                {
                    report.AppendLine($"Kampanye: {campaign.Title}");
                    report.AppendLine($"Dana terkumpul: {collected.GetValueOrDefault(campaign.Id):F2}");
                    report.AppendLine($"Dana tersalurkan (bukti terverifikasi): {disbursed.GetValueOrDefault(campaign.Id):F2}");
                    report.AppendLine();
                }
                report.AppendLine($"TOTAL DANA TERKUMPUL: {collected.Values.Sum():F2}");
                report.AppendLine($"TOTAL DANA TERSALURKAN: {disbursed.Values.Sum():F2}");
            }
            else if (format.Equals("csv", StringComparison.OrdinalIgnoreCase))
            {
                report.AppendLine("Kampanye,Dana Terkumpul,Dana Tersalurkan");
                foreach (var campaign in campaigns)
                {
                    string title = campaign.Title;
                    string firstNonWhitespace = title.TrimStart();
                    if (firstNonWhitespace.StartsWith('=') || firstNonWhitespace.StartsWith('+') || firstNonWhitespace.StartsWith('-') || firstNonWhitespace.StartsWith('@'))
                        title = "'" + title;
                    title = title.Replace("\"", "\"\"");
                    report.AppendLine($"\"{title}\",{collected.GetValueOrDefault(campaign.Id).ToString("F2", CultureInfo.InvariantCulture)},{disbursed.GetValueOrDefault(campaign.Id).ToString("F2", CultureInfo.InvariantCulture)}");
                }
                report.AppendLine($"\"TOTAL\",{collected.Values.Sum().ToString("F2", CultureInfo.InvariantCulture)},{disbursed.Values.Sum().ToString("F2", CultureInfo.InvariantCulture)}");
            }
            else
            {
                return BadRequest("Format ekspor harus csv atau txt.");
            }

            string fileName = $"laporan-transparansi-{DateTime.Now:yyyyMMdd-HHmmss}.{(asText ? "txt" : "csv")}";
            return File(Encoding.UTF8.GetBytes(report.ToString()), asText ? "text/plain; charset=utf-8" : "text/csv; charset=utf-8", fileName);
        }
    }
}
