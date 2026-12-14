using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Donacare.Models.PBO;

namespace Donacare.Models
{
    [Table("penyaluran")]
    public class Distribution
    {
        [Key]
        [Column("id_penyaluran")]
        public int Id { get; set; }

        [Column("id_kampanye")]
        public int CampaignId { get; set; }

        [Column("id_penerima")]
        public int? RecipientId { get; set; }

        [Column("id_pengaju")]
        public int RequestedBy { get; set; }

        [Column("jumlah")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(1000)]
        [Column("tujuan")]
        public string Purpose { get; set; } = string.Empty;

        [StringLength(30)]
        [Column("status_persetujuan")]
        public string ApprovalStatus { get; set; } = "Menunggu";

        [StringLength(255)]
        [Column("bukti_penyaluran")]
        public string? ProofPath { get; set; }

        [StringLength(30)]
        [Column("status_verifikasi_bukti")]
        public string ProofVerificationStatus { get; set; } = "BelumDiunggah";

        [Column("diverifikasi_oleh")]
        public int? ProofVerifiedBy { get; set; }

        [Column("catatan_verifikasi_bukti")]
        public string? ProofVerificationNotes { get; set; }

        [Column("tanggal_diajukan")]
        public DateTime RequestedAt { get; set; } = DateTime.Now;

        [Column("tanggal_bukti_diunggah")]
        public DateTime? ProofUploadedAt { get; set; }

        [Column("tanggal_bukti_diverifikasi")]
        public DateTime? ProofVerifiedAt { get; set; }

        [ForeignKey(nameof(CampaignId))]
        public Campaign? Campaign { get; set; }

        [ForeignKey(nameof(RecipientId))]
        public PenerimaDonasi? Recipient { get; set; }

        [ForeignKey(nameof(RequestedBy))]
        public PenggunaPBO? Requester { get; set; }

        [ForeignKey(nameof(ProofVerifiedBy))]
        public PenggunaPBO? ProofVerifier { get; set; }

        public ICollection<DistributionApproval> Approvals { get; set; } = new List<DistributionApproval>();
    }
}
