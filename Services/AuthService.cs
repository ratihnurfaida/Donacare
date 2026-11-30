using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Donacare.Abstraction;
using Donacare.Data;
using Donacare.Factories;
using Donacare.Models;
using Donacare.Models.PBO;
using Microsoft.EntityFrameworkCore;

namespace Donacare.Services
{
    public class AuthService : IAuthService
    {
        private readonly DonacareContext _context;

        public AuthService(DonacareContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string Message, PenggunaPBO? User)> RegisterAsync(
            string nama, string email, string password, string role, string? studentNumber)
        {
            if (await _context.Users.AnyAsync(u => u.Email == email))
            {
                return (false, "Email sudah terdaftar.", null);
            }

            string validRole = (role == "Penyelenggara" || role == "Organizer") ? "Penyelenggara" : "Mahasiswa";
            string hashedPassword = HashPassword(password);

            PenggunaPBO newUser = UserFactory.CreateUser(validRole, nama, email, hashedPassword, studentNumber);

            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            await LogActivityAsync(newUser.Id, "Register", $"Pengguna baru mendaftar sebagai {validRole}: {newUser.Email}");

            return (true, "Registrasi berhasil. Silakan login.", newUser);
        }

        public async Task<(bool Success, string Message, PenggunaPBO? User)> LoginAsync(string email, string password)
        {
            string hashedPassword = HashPassword(password);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.PasswordHash == hashedPassword);

            if (user == null)
            {
                return (false, "Email atau password salah.", null);
            }

            if (user.AccountStatus == "Ditangguhkan")
            {
                return (false, "Akun Anda sedang ditangguhkan oleh Admin.", null);
            }

            await LogActivityAsync(user.Id, "Login", $"Pengguna {user.Nama} ({user.Role}) berhasil login.");
            return (true, "Login berhasil.", user);
        }

        public async Task LogActivityAsync(int userId, string activity, string description)
        {
            var log = new ActivityLog
            {
                UserId = userId,
                Activity = activity,
                Description = description,
                CreatedAt = DateTime.Now
            };

            _context.ActivityLogs.Add(log);
            await _context.SaveChangesAsync();
        }

        public async Task SeedDefaultAdminAsync()
        {
            if (!await _context.Users.AnyAsync(u => u.Role == "Admin"))
            {
                var admin = UserFactory.CreateUser("Admin", "Administrator Kampus", "admin@donacare.ac.id", HashPassword("Admin123!"));
                _context.Users.Add(admin);
                await _context.SaveChangesAsync();

                await LogActivityAsync(admin.Id, "SeedAdmin", "Akun Admin default dibuat oleh sistem.");
            }
        }

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }
}
