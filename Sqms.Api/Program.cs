using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Sqms.Api.Auth;
using Sqms.Core.Common;
using Sqms.Core.Data;
using Sqms.Core.Models;
using Sqms.Core.Services;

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

        // 401 and 403 answer with a JSON body (ProblemDetails) instead of an empty response,
        // so a client (and Postman tests) can read why. There are no cookies in the API,
        // so these are never redirects to a login page.
        options.Events = new JwtBearerEvents
        {
            // 401: no token, invalid token or expired token.
            OnChallenge = async context =>
            {
                context.HandleResponse();   // replace the default empty 401
                string detail = context.AuthenticateFailure is SecurityTokenExpiredException
                    ? "The access token has expired. Get a new one from POST /api/auth/refresh."
                    : context.AuthenticateFailure != null
                        ? "The access token is invalid."
                        : "An access token is required. Log in with POST /api/auth/login and send it as 'Authorization: Bearer <token>'.";

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.Headers.WWWAuthenticate = "Bearer";
                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Unauthorized",
                    Detail = detail,
                    Instance = context.Request.Path
                }, options: null, contentType: "application/problem+json");
            },
            // 403: valid token, but the role is not allowed for this endpoint.
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Forbidden",
                    Detail = "Your role is not allowed to use this endpoint.",
                    Instance = context.Request.Path
                }, options: null, contentType: "application/problem+json");
            }
        };
    });
builder.Services.AddAuthorization();

// ProblemDetails for other error responses that have no body (e.g. 404 unknown route,
// 405 wrong HTTP method) and for unhandled exceptions (500), so every error is JSON.
builder.Services.AddProblemDetails();

builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<RefreshTokenService>();

// Business rules from Core: the same QueryService as the Web app.
builder.Services.AddScoped<QueryService>();

// Enums travel as names ("InProgress", "High") instead of numbers, so JSON is readable
// in Postman; numbers are still accepted on input.
// AllowInputFormatterExceptionMessages = false: a body that cannot be read (e.g. "status": "Done")
// still gets 400, but without .NET type names in the error message.
builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.AllowInputFormatterExceptionMessages = false;
    });
// OpenAPI document at /openapi/v1.json in Development (from the project template).
// The transformer adds a "Bearer" security scheme to the document, so Swagger UI shows an
// "Authorize" button where a JWT can be pasted once and sent with every request.
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste the accessToken from POST /api/auth/login (without the word Bearer)."
        };
        // Apply the scheme to every endpoint; endpoints without [Authorize] simply ignore the header.
        document.Security =
        [
            new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }
        ];
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// Same idempotent seeder as the Web app: only adds what is missing, so the API also
// works on a fresh database (Postman needs the demo accounts and queries).
await DbSeeder.SeedAsync(app.Services, app.Configuration["Seed:DemoPassword"]);

// Errors as JSON: unhandled exceptions -> 500 ProblemDetails (no HTML error page),
// empty 4xx/5xx responses (404, 405, ...) -> ProblemDetails.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Swagger UI (bonus) at /swagger: a test page built from the OpenAPI document above.
    // Only the UI package is used; the document itself comes from .NET's built-in OpenAPI support.
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "SQMS API v1");
    });
}

// No UseHttpsRedirection in the API: a redirect would come after the client already sent its
// token over plain HTTP, and many API clients do not follow redirects. (Microsoft's guidance
// for Web APIs.) In production the API would listen on HTTPS only.

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
