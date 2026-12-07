
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

using Donacare.Data;
using Donacare.Exceptions;
using Donacare.Abstractions.PBO;
using Donacare.Models;
using Donacare.Models.PBO;

namespace Donacare.Services.PBO
{
    // INHERITANCE + INTERFACE
    public class DonationService :
        DonacareServiceBase,
        IDonationService
    {
        private readonly DonacareContext _context;

        // COLLECTION
        private readonly List<(string Kampanye, decimal Nominal)>
            _transaksi = new();

        // Constructor untuk koneksi database
        public DonationService(DonacareContext context)
        {
            _context = context;
        }

        // =====================================
        // 1. FUNGSI PBO LAMA
        // =====================================

        public bool CatatDonasi(
            KampanyePBO kampanye,
            decimal nominal
        )
        {
            ArgumentNullException.ThrowIfNull(kampanye);

            if (nominal <= 0 ||
                string.IsNullOrWhiteSpace(kampanye.NamaKampanye))
            {
                return false;
            }

            _transaksi.Add(
                (kampanye.NamaKampanye, nominal)
            );

            kampanye.DanaTerkumpul += nominal;

            return true;
        }

        public decimal HitungTotalDonasi()
        {
            return _transaksi.Sum(x => x.Nominal);
        }

        // DICTIONARY
        public Dictionary<string, decimal>
            RekapDonasiPerKampanye()
        {
            return _transaksi
                .GroupBy(x => x.Kampanye)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(x => x.Nominal)
                );
        }

        // =====================================
        // 2. SIMPAN DONASI KE DATABASE
        // =====================================

        public async Task<Donation> SimpanDonasiAsync(
            Donation donation)
        {
            ArgumentNullException.ThrowIfNull(donation);

            if (donation.Amount <= 0)
            {
                throw new InvalidDonationException(
                    "Jumlah donasi harus lebih dari nol."
                );
            }

            if (donation.CampaignId <= 0 ||
                donation.UserId <= 0 ||
                string.IsNullOrWhiteSpace(donation.PaymentMethod))
            {
                throw new InvalidDonationException(
                    "Data donasi belum lengkap."
                );
            }

            bool campaignExists = await _context.Campaigns
                .AnyAsync(c => c.Id == donation.CampaignId
                    && c.CampaignStatus == "Aktif");

            if (!campaignExists)
            {
                throw new InvalidDonationException(
                    "Kampanye tidak ditemukan atau tidak aktif."
                );
            }

            bool studentExists = await _context.Users
                .AnyAsync(u => u.Id == donation.UserId
                    && u.Role == "Mahasiswa"
                    && u.AccountStatus == "Aktif");

            if (!studentExists)
            {
                throw new InvalidDonationException(
                    "Akun mahasiswa tidak ditemukan atau tidak aktif."
                );
            }

            donation.DonationStatus = "Menunggu";
            donation.DonationDate = DateTime.Now;

            await _context.Donations.AddAsync(donation);
            await _context.SaveChangesAsync();

            return donation;
        }

        // =====================================
        // 3. MENGAMBIL RIWAYAT DONASI
        // =====================================

        public async Task<List<Donation>>
            GetRiwayatDonasiAsync(int userId)
        {
            return await _context.Donations
                .Include(d => d.Campaign)
                .Where(d => d.UserId == userId)
                .OrderByDescending(d => d.DonationDate)
                .ToListAsync();
        }

        // =====================================
        // 4. IMPLEMENTASI ABSTRACT CLASS
        // =====================================

        public override string Proses()
        {
            return $"Total donasi tercatat: " +
                $"{HitungTotalDonasi():N0}";
        }

        public override string NamaModul()
        {
            return "Layanan Donasi Donacare";
        }
    }
}
