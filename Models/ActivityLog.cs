using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Donacare.Models.PBO;

namespace Donacare.Models
{
    [Table("log_aktivitas")]
    public class ActivityLog
    {
        [Key]
        [Column("id_log")]
        public int Id { get; set; }

        [Column("id_pengguna")]
        public int UserId { get; set; }

        [Column("aktivitas")]
        public string Activity { get; set; } = string.Empty;

        [Column("deskripsi")]
        public string Description { get; set; } = string.Empty;

        [Column("tanggal_aktivitas")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("UserId")]
        public PenggunaPBO? User { get; set; }
    }
}
