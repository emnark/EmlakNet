using System.Globalization;
using EmlakNet.Web.Services;
using EmlakNet.Web.Data;
using EmlakNet.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;
var _ = typeof(Microsoft.ML.Trainers.LightGbm.LightGbmRegressionTrainer);

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
var builder = WebApplication.CreateBuilder(args);

// 1. EF Core Code-First (MS SQL Server LocalDB)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));


// 2. ASP.NET Core Identity (Rol Tabanl� �yelik)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddScoped<IEmailService, SmtpEmailService>();
var mlModelPath = Path.Combine(builder.Environment.ContentRootPath, "MLModels", "housing_price_model.zip");
builder.Services.AddPredictionEnginePool<HousingModelInput, HousingModelOutput>()
    .FromFile(modelName: "HousingPriceModel", filePath: mlModelPath, watchForChanges: true);

builder.Services.AddScoped<IValuationService, MlValuationService>();
builder.Services.AddSingleton<CityDataService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<IComparisonService, ComparisonService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();
await DbInitializer.InitializeAsync(app.Services);
if (app.Environment.IsDevelopment())
{
    await DemoListingSeeder.SeedAsync(app.Services);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication(); // Giri� kontrol� (Authorization'dan �NCE olmal�!)
app.UseAuthorization();  // Rol/yetki kontrol�

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();