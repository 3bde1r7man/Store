using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Store.Data;
using Store.Models;
using Store.Services;
using Store.Settings;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// SQLite does not create missing folders, so make sure "db/" exists.
var databaseFile = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connectionString).DataSource;
var databaseDirectory = Path.GetDirectoryName(Path.GetFullPath(databaseFile));
if (!string.IsNullOrEmpty(databaseDirectory))
{
    Directory.CreateDirectory(databaseDirectory);
}

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});

// Bind "PaymentSettings" from appsettings.json (it was never registered, so
// both payment methods always looked disabled at checkout).
builder.Services.Configure<PaymentSettings>(
    builder.Configuration.GetSection("PaymentSettings"));

builder.Services.AddScoped<ShoppingCartService>();
builder.Services.AddScoped<ProductImageService>();

// Antiforgery validation reads the form before [RequestSizeLimit] /
// [RequestFormLimits] on the action are applied, so multi-image uploads
// (up to 10 x 25 MB) must be allowed globally as well.
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = ProductImageService.MaximumRequestSize;
});
builder.Services.Configure<IISServerOptions>(options =>
{
    options.MaxRequestBodySize = ProductImageService.MaximumRequestSize;
});
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = ProductImageService.MaximumRequestSize;
});

builder.Services.AddDefaultIdentity<User>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Apply pending migrations and (optionally) seed an admin account.
using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await database.Database.MigrateAsync();
    await IdentitySeeder.SeedAdminAsync(scope.ServiceProvider, app.Configuration);
}

// Make sure the product image folder exists.
if (!string.IsNullOrEmpty(app.Environment.WebRootPath))
{
    Directory.CreateDirectory(Path.Combine(app.Environment.WebRootPath, "uploads", "products"));
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();
