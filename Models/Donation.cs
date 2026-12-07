
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Donacare.Models.PBO;

namespace Donacare.Models
{
    [Table("donasi")]
    public class Donation
    {
        [Key]
        [Column("id_donasi")]
        public int Id { get; set; }

        [Column("id_kampanye")]
        public int CampaignId { get; set; }

        [Column("id_pengguna")]
        public int UserId { get; set; }

        [Column("jumlah_donasi")]
        public decimal Amount { get; set; }

        [Column("metode_pembayaran")]
        public string PaymentMethod { get; set; } = string.Empty;

        [Column("nomor_referensi")]
        public string? ReferenceNumber { get; set; }

        [Column("status_donasi")]
        public string DonationStatus { get; set; } = "Menunggu";

        [Column("tanggal_donasi")]
        public DateTime DonationDate { get; set; } = DateTime.Now;

        // Relasi ke kampanye
        [ForeignKey(nameof(CampaignId))]
        public Campaign? Campaign { get; set; }

        // Relasi ke pengguna
        [ForeignKey(nameof(UserId))]
        public PenggunaPBO? User { get; set; }
    }
}
