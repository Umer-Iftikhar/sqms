using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sqms.Api.Auth;
using Sqms.Core.Common;
using Sqms.Core.Data;
using Sqms.Core.Models;

var builder = WebApplication.CreateBuilder(args);

// Database: the same SqmsDB as the Web app (models and migrations live in Core).
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

// Identity WITHOUT cookies (AddIdentityCore, not AddIdentity): we only need UserManager
// to check passwords and read roles. Same user store as the Web app, so the same
// accounts work in both.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// JWT settings: checked once at startup so the API never runs with the public sample key.
var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
jwt.Validate();
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));

// JWT bearer is the default (and only) authentication scheme: no cookies in the API.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Keep claim names exactly as written in the token ("sub", "role", "departmentId")
        // instead of renaming them to long .NET claim URIs.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwt.KeyBytes),
            ValidateLifetime = true,
            // Default tolerance is 5 minutes, which would keep a 15-minute token alive for ~20.
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = JwtRegisteredClaimNames.Name,
            RoleClaimType = SqmsClaimTypes.Role,   // makes [Authorize(Roles = ...)] read "role"
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<RefreshTokenService>();

builder.Services.AddControllers();
// OpenAPI document at /openapi/v1.json in Development (from the project template).
builder.Services.AddOpenApi();

var app = builder.Build();

// Same idempotent seeder as the Web app: only adds what is missing, so the API also
// works on a fresh database (Postman needs the demo accounts and queries).
await DbSeeder.SeedAsync(app.Services, app.Configuration["Seed:DemoPassword"]);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
