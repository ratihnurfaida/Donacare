using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Donacare.Models
{
    [Table("kampanye")]
    public class Campaign
    {
        [Key]
        [Column("id_kampanye")]
        public int Id { get; set; }

        [Column("id_organisasi")]
        public int OrganizationId { get; set; }

        [Column("judul")]
        public string Title { get; set; } = string.Empty;

        [Column("deskripsi")]
        public string Description { get; set; } = string.Empty;

        [StringLength(255)]
        [Column("lokasi_bencana")]
        public string? DisasterLocation { get; set; }

        [StringLength(100)]
        [Column("bank_kampanye")]
        public string? BankName { get; set; }

        [StringLength(100)]
        [Column("rekening_kampanye")]
        public string? BankAccountNumber { get; set; }

        [StringLength(100)]
        [Column("pemilik_rekening_kampanye")]
        public string? BankAccountName { get; set; }

        [Column("dokumen_pendukung")]
        public string? SupportingDocument { get; set; }

        // Penanggung jawab (PJ) disimpan per kampanye, bukan diambil dari akun organisasi.
        // Nullable agar kampanye lama tetap dapat dibaca.
        [StringLength(100)]
        [Column("pj_nama")]
        public string? PicName { get; set; }

        [StringLength(100)]
        [Column("pj_jabatan")]
        public string? PicPosition { get; set; }

        [StringLength(30)]
        [Column("pj_telepon")]
        public string? PicPhone { get; set; }

        [StringLength(100)]
        [Column("pj_email")]
        public string? PicEmail { get; set; }

        [Column("tanggal_penyerahan", TypeName = "date")]
        public DateTime? HandoverDate { get; set; }

        [Column("target_dana")]
        public decimal TargetAmount { get; set; }

        [Column("tanggal_mulai")]
        public DateTime StartDate { get; set; }

        [Column("tanggal_selesai")]
        public DateTime EndDate { get; set; }

        [Column("status_kampanye")]
        public string CampaignStatus { get; set; } = "Menunggu"; // Menunggu, Aktif, Ditangguhkan, Ditolak, Selesai, Dibatalkan

        [Column("disetujui_oleh")]
        public int? ApprovedBy { get; set; }

        [Column("tanggal_dibuat")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("OrganizationId")]
        public Organization? Organization { get; set; }
    }
}
