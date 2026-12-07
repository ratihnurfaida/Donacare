
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Donacare.Models.PBO;

namespace Donacare.Models
{
    [Table("verifikasi_pembayaran")]
    public class PaymentVerification
    {
        [Key]
        [Column("id_verifikasi")]
        public int Id { get; set; }

        [Column("id_donasi")]
        public int DonationId { get; set; }

        [Column("bukti_pembayaran")]
        public string PaymentProof { get; set; } = string.Empty;

        [Column("diverifikasi_oleh")]
        public int? VerifiedBy { get; set; }

        [Column("status_verifikasi")]
        public string VerificationStatus { get; set; } = "Menunggu";

        [Column("catatan_verifikasi")]
        public string? VerificationNotes { get; set; }

        [Column("tanggal_verifikasi")]
        public DateTime? VerificationDate { get; set; }

        // Relasi dengan transaksi donasi
        [ForeignKey(nameof(DonationId))]
        public Donation? Donation { get; set; }

        // Relasi dengan admin yang memverifikasi
        [ForeignKey(nameof(VerifiedBy))]
        public PenggunaPBO? Verifier { get; set; }
    }
}
