
using System.Collections.Generic;
using System.Threading.Tasks;
using Donacare.Models;
using Donacare.Models.PBO;

namespace Donacare.Abstractions.PBO
{
    public interface IDonationService
    {
        // Fungsi PBO yang sudah ada
        bool CatatDonasi(KampanyePBO kampanye, decimal nominal);

        decimal HitungTotalDonasi();

        Dictionary<string, decimal> RekapDonasiPerKampanye();

        // Fungsi transaksi database
        Task<Donation> SimpanDonasiAsync(Donation donation);

        Task<List<Donation>> GetRiwayatDonasiAsync(int userId);
    }
}
