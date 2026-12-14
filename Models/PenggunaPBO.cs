using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Donacare.Models.PBO
{
    [Table("pengguna")]
    public class PenggunaPBO
    {
        [Key]
        [Column("id_pengguna")]
        public int Id { get; set; }

        [Column("nama_lengkap")] 
        public string Nama { get; set; } = string.Empty;

        [Column("email")]
        public string Email { get; set; } = string.Empty;

        [Column("kata_sandi")]
        public string PasswordHash { get; set; } = string.Empty;

        [Column("nomor_mahasiswa")]
        public string? StudentNumber { get; set; }

        [Column("peran")]
        public string Role { get; set; } = "Mahasiswa"; // Admin, Penyelenggara, Mahasiswa

        [Column("status_akun")]
        public string AccountStatus { get; set; } = "Aktif"; // Menunggu, Aktif, Ditangguhkan

        [Column("tanggal_dibuat")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public virtual string GetDashboardUrl()
        {
            return "/Student/Index";
        }
    }

    public class Admin : PenggunaPBO
    {
        public Admin()
        {
            Role = "Admin";
        }

        public override string GetDashboardUrl() => "/Admin/Dashboard";
    }

    public class Mahasiswa : PenggunaPBO
    {
        public Mahasiswa()
        {
            Role = "Mahasiswa";
        }

        public override string GetDashboardUrl() => "/Student/Index";
    }

    public class Penyelenggara : PenggunaPBO
    {
        public Penyelenggara()
        {
            Role = "Penyelenggara";
        }

        public override string GetDashboardUrl() => "/Organizer/Index";
    }
}