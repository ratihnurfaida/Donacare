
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

        // =====================================
        // DATABASE TABLES
        // =====================================

        public DbSet<PenggunaPBO> Users { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<Organization> Organizations { get; set; }
        public DbSet<Campaign> Campaigns { get; set; }
        public DbSet<PenerimaDonasi> Recipients { get; set; }
        public DbSet<Donation> Donations { get; set; }
        public DbSet<PaymentVerification> PaymentVerifications { get; set; }
        public DbSet<Distribution> Distributions { get; set; }
        public DbSet<DistributionApproval> DistributionApprovals { get; set; }
        public DbSet<CampaignComplaint> CampaignComplaints { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =====================================
            // 1. KONFIGURASI PENGGUNA
            // =====================================

            modelBuilder.Entity<PenggunaPBO>(entity =>
            {
                entity.ToTable("pengguna");

                entity.HasKey(u => u.Id);

                entity.Property(u => u.Id)
                    .HasColumnName("id_pengguna");

                entity.Property(u => u.Nama)
                    .HasColumnName("nama_lengkap");

                entity.Property(u => u.Email)
                    .HasColumnName("email");

                entity.Property(u => u.PasswordHash)
                    .HasColumnName("kata_sandi");

                entity.Property(u => u.StudentNumber)
                    .HasColumnName("nomor_mahasiswa");

                entity.Property(u => u.Role)
                    .HasColumnName("peran")
                    .HasColumnType("enum('Admin','Penyelenggara','Mahasiswa')")
                    .IsRequired();

                entity.Property(u => u.AccountStatus)
                    .HasColumnName("status_akun")
                    .HasColumnType("enum('Menunggu','Aktif','Ditangguhkan')")
                    .IsRequired();

                entity.Property(u => u.CreatedAt)
                    .HasColumnName("tanggal_dibuat");

                entity.HasIndex(u => u.Email)
                    .IsUnique();
            });

            // Inheritance: Table Per Hierarchy (TPH)
            modelBuilder.Entity<PenggunaPBO>()
                .HasDiscriminator<string>(nameof(PenggunaPBO.Role))
                .HasValue<Admin>("Admin")
                .HasValue<Mahasiswa>("Mahasiswa")
                .HasValue<Penyelenggara>("Penyelenggara");

            // =====================================
            // 2. KONFIGURASI ORGANISASI
            // =====================================

            modelBuilder.Entity<Organization>(entity =>
            {
                entity.ToTable("organisasi");

                entity.HasKey(o => o.Id);

                entity.HasOne(o => o.User)
                    .WithMany()
                    .HasForeignKey(o => o.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // =====================================
            // 3. KONFIGURASI KAMPANYE
            // =====================================

            modelBuilder.Entity<Campaign>(entity =>
            {
                entity.ToTable("kampanye");

                entity.HasKey(c => c.Id);

                entity.Property(c => c.TargetAmount)
                    .HasColumnType("decimal(15,2)");

                entity.HasOne(c => c.Organization)
                    .WithMany()
                    .HasForeignKey(c => c.OrganizationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // =====================================
            // 4. KONFIGURASI ACTIVITY LOG
            // =====================================

            modelBuilder.Entity<ActivityLog>()
                .ToTable("log_aktivitas");

            // =====================================
            // 5. KONFIGURASI PENERIMA DONASI
            // =====================================

            modelBuilder.Entity<PenerimaDonasi>(entity =>
            {
                entity.ToTable("penerima_donasi");

                entity.HasKey(p => p.Id);

                entity.HasOne(p => p.Campaign)
                    .WithMany()
                    .HasForeignKey(p => p.CampaignId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // =====================================
            // 6. KONFIGURASI DONASI
            // =====================================

            modelBuilder.Entity<Donation>(entity =>
            {
                entity.ToTable("donasi");

                entity.HasKey(d => d.Id);

                entity.Property(d => d.Amount)
                    .HasColumnType("decimal(15,2)");

                entity.HasOne(d => d.Campaign)
                    .WithMany()
                    .HasForeignKey(d => d.CampaignId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.User)
                    .WithMany()
                    .HasForeignKey(d => d.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // =====================================
            // 7. KONFIGURASI VERIFIKASI PEMBAYARAN
            // =====================================

            modelBuilder.Entity<PaymentVerification>(entity =>
            {
                entity.ToTable("verifikasi_pembayaran");

                entity.HasKey(v => v.Id);

                entity.HasOne(v => v.Donation)
                    .WithMany()
                    .HasForeignKey(v => v.DonationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(v => v.Verifier)
                    .WithMany()
                    .HasForeignKey(v => v.VerifiedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Distribution>(entity =>
            {
                entity.ToTable("penyaluran");
                entity.HasKey(d => d.Id);
                entity.Property(d => d.Amount).HasColumnType("decimal(15,2)");

                entity.HasOne(d => d.Campaign)
                    .WithMany()
                    .HasForeignKey(d => d.CampaignId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.Recipient)
                    .WithMany()
                    .HasForeignKey(d => d.RecipientId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.Requester)
                    .WithMany()
                    .HasForeignKey(d => d.RequestedBy)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.ProofVerifier)
                    .WithMany()
                    .HasForeignKey(d => d.ProofVerifiedBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<DistributionApproval>(entity =>
            {
                entity.ToTable("persetujuan_penyaluran");
                entity.HasKey(a => a.Id);

                entity.HasOne(a => a.Distribution)
                    .WithMany(d => d.Approvals)
                    .HasForeignKey(a => a.DistributionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Admin)
                    .WithMany()
                    .HasForeignKey(a => a.AdminId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CampaignComplaint>(entity =>
            {
                entity.ToTable("pengaduan_kampanye");
                entity.HasKey(c => c.Id);

                entity.HasOne(c => c.Campaign)
                    .WithMany()
                    .HasForeignKey(c => c.CampaignId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Reporter)
                    .WithMany()
                    .HasForeignKey(c => c.ReporterId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Handler)
                    .WithMany()
                    .HasForeignKey(c => c.HandledBy)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
