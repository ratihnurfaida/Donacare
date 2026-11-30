using System.Threading.Tasks;
using Donacare.Models.PBO;

namespace Donacare.Abstraction
{
    public interface IAuthService
    {
        Task<(bool Success, string Message, PenggunaPBO? User)> RegisterAsync(string nama, string email, string password, string role, string? studentNumber);
        Task<(bool Success, string Message, PenggunaPBO? User)> LoginAsync(string email, string password);
        Task LogActivityAsync(int userId, string activity, string description);
        Task SeedDefaultAdminAsync();
    }
}
