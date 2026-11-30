using System;
using Donacare.Models.PBO;

namespace Donacare.Factories
{
    public static class UserFactory
    {
        public static PenggunaPBO CreateUser(string role, string nama, string email, string passwordHash, string? studentNumber = null)
        {
            PenggunaPBO user = role switch
            {
                "Admin" => new Admin(),
                "Penyelenggara" or "Organizer" => new Penyelenggara(),
                _ => new Mahasiswa()
            };

            user.Nama = nama;
            user.Email = email;
            user.PasswordHash = passwordHash;
            user.StudentNumber = (user.Role == "Mahasiswa") ? studentNumber : null;
            user.AccountStatus = "Aktif";
            user.CreatedAt = DateTime.Now;

            return user;
        }
    }
}
