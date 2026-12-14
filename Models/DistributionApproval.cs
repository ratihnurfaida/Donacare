using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Donacare.Models.PBO;

namespace Donacare.Models
{
    [Table("persetujuan_penyaluran")]
    public class DistributionApproval
    {
        [Key]
        [Column("id_persetujuan")]
        public int Id { get; set; }

        [Column("id_penyaluran")]
        public int DistributionId { get; set; }

        [Column("id_admin")]
        public int AdminId { get; set; }

        [Required]
        [StringLength(30)]
        [Column("status")]
        public string Status { get; set; } = string.Empty;

        [StringLength(1000)]
        [Column("catatan")]
        public string? Notes { get; set; }

        [Column("tanggal_diproses")]
        public DateTime ProcessedAt { get; set; } = DateTime.Now;

        [ForeignKey(nameof(DistributionId))]
        public Distribution? Distribution { get; set; }

        [ForeignKey(nameof(AdminId))]
        public PenggunaPBO? Admin { get; set; }
    }
}
