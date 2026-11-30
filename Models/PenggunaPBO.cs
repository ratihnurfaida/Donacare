using System;

namespace Donacare.Models.PBO
{
    // ENCAPSULATION: menggunakan get dan set
    // INHERITANCE: mewarisi BaseEntity
    public class PenggunaPBO : BaseEntity
    {
        public string Nama { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string? StudentNumber { get; set; }
        public string Role { get; set; } = "Student"; // Admin, Student, Organizer
        public string AccountStatus { get; set; } = "Active"; // Active, Suspended

        // POLYMORPHISM: dapat di-override oleh class turunan
        public virtual string GetDashboardUrl()
        {
            return "/Student/Index";
        }
    }

    // INHERITANCE & POLYMORPHISM: Turunan PenggunaPBO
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
            Role = "Student";
        }

        public override string GetDashboardUrl() => "/Student/Index";
    }

    public class Penyelenggara : PenggunaPBO
    {
        public Penyelenggara()
        {
            Role = "Organizer";
        }

        public override string GetDashboardUrl() => "/Organizer/Index";
    }
}