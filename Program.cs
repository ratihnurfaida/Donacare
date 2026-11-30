using Donacare.Abstraction;
using Donacare.Data;
using Donacare.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Mengambil connection string dari User Secrets / appsettings.json
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection");

// Menghubungkan aplikasi ke database MySQL (lewati koneksi jaringan saat EF Design-Time)
if (!EF.IsDesignTime && !string.IsNullOrEmpty(connectionString))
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
            "server=127.0.0.1;port=3306;database=donacare_db;user=root;password=;",
            new MySqlServerVersion(new Version(8, 0, 30))
        )
    );
}

// Mendaftarkan layanan Session untuk menyimpan status login
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Mendaftarkan Dependency Injection untuk Modul Anggota 1
builder.Services.AddScoped<IAuthService, AuthService>();

// Menambahkan layanan MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Seeding akun Admin default hanya saat aplikasi benar-benar dijalankan (bukan saat Add-Migration)
if (!EF.IsDesignTime)
{
    using (var scope = app.Services.CreateScope())
    {
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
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