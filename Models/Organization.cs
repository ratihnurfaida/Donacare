using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Donacare.Models.PBO;

namespace Donacare.Models
{
    [Table("organisasi")]
    public class Organization
    {
        [Key]
        [Column("id_organisasi")]
        public int Id { get; set; }

        [Column("id_pengguna")]
        public int UserId { get; set; }

        [Column("nama_organisasi")]
        public string OrganizationName { get; set; } = string.Empty;

        [Column("jenis_organisasi")]
        public string OrganizationType { get; set; } = string.Empty;

        [Column("deskripsi")]
        public string Description { get; set; } = string.Empty;

        [Column("dokumen_path")]
        public string? DocumentPath { get; set; }

        [Column("status_verifikasi")]
        public string VerificationStatus { get; set; } = "Menunggu"; // Menunggu, Disetujui, Ditolak

        [Column("diverifikasi_oleh")]
        public int? VerifiedBy { get; set; }

        [Column("tanggal_dibuat")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("UserId")]
        public PenggunaPBO? User { get; set; }
    }
}
