
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Donacare.Models
{
    [Table("penerima_donasi")]
    public class PenerimaDonasi
    {
        [Key]
        [Column("id_penerima")]
        public int Id { get; set; }

        [Column("id_kampanye")]
        public int CampaignId { get; set; }

        [Required]
        [StringLength(100)]
        [Column("nama_penerima")]
        public string RecipientName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        [Column("jenis_penerima")]
        public string RecipientType { get; set; } = string.Empty;

        [Column("deskripsi")]
        public string? Description { get; set; }

        [StringLength(255)]
        [Column("dokumen_pendukung")]
        public string? SupportingDocument { get; set; }

        [Column("status_verifikasi")]
        public string VerificationStatus { get; set; } = "Menunggu";

        [Column("diverifikasi_oleh")]
        public int? VerifiedBy { get; set; }

        [Column("catatan_verifikasi")]
        public string? VerificationNotes { get; set; }

        // Relasi dengan kampanye
        [ForeignKey(nameof(CampaignId))]
        public Campaign? Campaign { get; set; }
    }
}
