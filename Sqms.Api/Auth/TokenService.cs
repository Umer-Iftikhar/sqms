using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sqms.Core.Common;
using Sqms.Core.Models;

namespace Sqms.Api.Auth;

// Creates the short-lived access token (JWT) sent with every API request as
// "Authorization: Bearer <token>". It is signed with HMAC-SHA256 using Jwt:Key,
// so the server can check it was not changed, without a database call.
public class TokenService
{
    private readonly JwtSettings _settings;

    public TokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    public (string Token, DateTime ExpiresOn) CreateAccessToken(ApplicationUser user, string role)
    {
        DateTime now = DateTime.UtcNow;
        DateTime expiresOn = now.AddMinutes(_settings.AccessTokenMinutes);

        // Claim names are kept exactly as written here (MapInboundClaims = false in Program.cs),
        // and are what ClaimsPrincipalExtensions.ToCurrentUser reads back.
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),                       // user id
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),    // unique id of this token
            new(SqmsClaimTypes.Role, role),
        };
        if (user.DepartmentId.HasValue)
        {
            claims.Add(new Claim(SqmsClaimTypes.DepartmentId, user.DepartmentId.Value.ToString()));
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresOn,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(_settings.KeyBytes), SecurityAlgorithms.HmacSha256),
        };

        string token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, expiresOn);
    }
}
