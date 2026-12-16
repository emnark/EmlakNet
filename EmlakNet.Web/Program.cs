using System.Globalization;
using EmlakNet.Web.Data;
using EmlakNet.Web.Models;
using EmlakNet.Web.Services;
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

// 2. ASP.NET Core Identity (Rol Tabanlı Üyelik)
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

// 3. Uygulama, ML.NET, Harita, Karşılaştırma ve Analiz Servisleri
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddSingleton<CityDataService>();

var mlModelPath = Path.Combine(builder.Environment.ContentRootPath, "MLModels", "housing_price_model.zip");
builder.Services.AddPredictionEnginePool<HousingModelInput, HousingModelOutput>()
    .FromFile(modelName: "HousingPriceModel", filePath: mlModelPath, watchForChanges: true);

builder.Services.AddScoped<IValuationService, MlValuationService>();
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

app.UseAuthentication(); // Giriş kontrolü (Authorization'dan ÖNCE olmalı!)
app.UseAuthorization();  // Rol/yetki kontrolü

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
