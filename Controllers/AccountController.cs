
using System.Threading.Tasks;
using Donacare.Abstraction;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Donacare.Controllers
{
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetInt32("UserId") != null)
            {
                string role = HttpContext.Session.GetString("Role") ?? "Mahasiswa";
                return RedirectByRole(role);
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var result = await _authService.LoginAsync(email, password);

            if (!result.Success || result.User == null)
            {
                ViewBag.Error = result.Message;
                return View();
            }

            HttpContext.Session.SetInt32("UserId", result.User.Id);
            HttpContext.Session.SetString("UserName", result.User.Nama);
            HttpContext.Session.SetString("Role", result.User.Role);

            // Arahkan pengguna sesuai role
            return RedirectByRole(result.User.Role);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(
            string nama,
            string email,
            string password,
            string role,
            string? studentNumber)
        {
            var result = await _authService.RegisterAsync(
                nama, email, password, role, studentNumber);

            if (!result.Success)
            {
                ViewBag.Error = result.Message;
                return View();
            }

            TempData["Success"] = result.Message;
            return RedirectToAction("Login");
        }

        public async Task<IActionResult> Logout()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");

            if (userId.HasValue)
            {
                await _authService.LogActivityAsync(
                    userId.Value,
                    "Logout",
                    "Pengguna keluar dari sistem.");
            }

            HttpContext.Session.Clear();

            return RedirectToAction("Login");
        }

        private IActionResult RedirectByRole(string role)
        {
            return role switch
            {
                "Admin" => RedirectToAction("Dashboard", "Admin"),

                "Penyelenggara" or "Organizer" =>
                    RedirectToAction("Index", "Organizer"),

                "Mahasiswa" =>
                    RedirectToAction("Dashboard", "Student"),

                _ => RedirectToAction("Login")
            };
        }
    }
}
