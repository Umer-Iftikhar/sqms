using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sqms.Core.Data;
using Sqms.Core.Models;
using Sqms.Core.Services;
using Sqms.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Database: the same SqmsDB is used by Web and Api (models/migrations live in Core).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity with cookie authentication (Assignment 3). Passwords are hashed by Identity.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddClaimsPrincipalFactory<SqmsClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// When an admin deactivates a user or changes their department we update the
// user's security stamp. Checking it every minute signs that user out quickly
// (default is 30 minutes).
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

// Services from Core (all business rules live there).
builder.Services.AddScoped<QueryService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<AdminService>();
builder.Services.AddScoped<NotificationService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Seed roles, admin, departments, categories and demo data (idempotent).
// The demo password comes from configuration (user-secrets locally) if set;
// otherwise the seeder uses its documented default.
await DbSeeder.SeedAsync(app.Services, app.Configuration["Seed:DemoPassword"]);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
