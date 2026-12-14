using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Donacare.Models.PBO;

namespace Donacare.Models
{
    [Table("pengaduan_kampanye")]
    public class CampaignComplaint
    {
        [Key]
        [Column("id_pengaduan")]
        public int Id { get; set; }

        [Column("id_kampanye")]
        public int CampaignId { get; set; }

        [Column("id_pelapor")]
        public int ReporterId { get; set; }

        [Required]
        [StringLength(2000)]
        [Column("isi_pengaduan")]
        public string Complaint { get; set; } = string.Empty;

        [StringLength(30)]
        [Column("status")]
        public string Status { get; set; } = "Menunggu";

        [Column("id_admin_penanganan")]
        public int? HandledBy { get; set; }

        [StringLength(2000)]
        [Column("tindak_lanjut")]
        public string? Resolution { get; set; }

        [Column("tanggal_dibuat")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Column("tanggal_ditindaklanjuti")]
        public DateTime? ResolvedAt { get; set; }

        [ForeignKey(nameof(CampaignId))]
        public Campaign? Campaign { get; set; }

        [ForeignKey(nameof(ReporterId))]
        public PenggunaPBO? Reporter { get; set; }

        [ForeignKey(nameof(HandledBy))]
        public PenggunaPBO? Handler { get; set; }
    }
}
