using Donacare.Models;
using Donacare.Models.PBO;
using Microsoft.EntityFrameworkCore;

namespace Donacare.Data
{
    public class DonacareContext : DbContext
    {
        public DonacareContext(DbContextOptions<DonacareContext> options)
            : base(options)
        {
        }

        public DbSet<PenggunaPBO> Users { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<Organization> Organizations { get; set; }
        public DbSet<Campaign> Campaigns { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PenggunaPBO>()
                .ToTable("Users")
                .HasDiscriminator<string>("Role")
                .HasValue<PenggunaPBO>("Base")
                .HasValue<Admin>("Admin")
                .HasValue<Mahasiswa>("Student")
                .HasValue<Penyelenggara>("Organizer");

            modelBuilder.Entity<PenggunaPBO>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Campaign>()
                .Property(c => c.TargetAmount)
                .HasColumnType("decimal(18,2)");
        }
    }
}
