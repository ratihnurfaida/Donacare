
using Donacare.Abstraction;
using Donacare.Abstractions.PBO;
using Donacare.Data;
using Donacare.Services;
using Donacare.Services.PBO;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Mengambil connection string ke database db_donasi_kampus
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? "server=127.0.0.1;port=3306;database=db_donasi_kampus;user=root;password=;";

// Menghubungkan aplikasi ke database MySQL
if (!EF.IsDesignTime)
{
    builder.Services.AddDbContext<DonacareContext>(options =>
        options.UseMySql(
            connectionString,
            ServerVersion.AutoDetect(connectionString)
        )
    );
}
else
{
    builder.Services.AddDbContext<DonacareContext>(options =>
        options.UseMySql(
            connectionString,
            new MySqlServerVersion(new Version(8, 0, 30))
        )
    );
}

// Mendaftarkan layanan Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// =====================================
// DEPENDENCY INJECTION
// =====================================

// Modul Anggota 1: Authentication
builder.Services.AddScoped<IAuthService, AuthService>();

// Modul Anggota 3: Donation
builder.Services.AddScoped<IDonationService, DonationService>();

// Menambahkan layanan MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Seeding akun Admin default saat aplikasi dijalankan
if (!EF.IsDesignTime)
{
    using (var scope = app.Services.CreateScope())
    {
        var authService = scope.ServiceProvider
            .GetRequiredService<IAuthService>();

        await authService.SeedDefaultAdminAsync();
    }
}

// Konfigurasi HTTP Request Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();
app.UseAuthorization();

// Konfigurasi routing MVC
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
