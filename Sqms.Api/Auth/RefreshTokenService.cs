using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Sqms.Core.Data;
using Sqms.Core.Models;

namespace Sqms.Api.Auth;

// Issues long-lived refresh tokens. The client uses one to get a new access token
// when the old one expires, without sending the password again.
// Only the SHA-256 hash is stored; the token itself is returned to the client once.
// Rotation, reuse detection and logout are added in Phase 7 task 3.
public class RefreshTokenService
{
    private readonly ApplicationDbContext _db;
    private readonly JwtSettings _settings;

    public RefreshTokenService(ApplicationDbContext db, IOptions<JwtSettings> settings)
    {
        _db = db;
        _settings = settings.Value;
    }

    public async Task<(string Token, DateTime ExpiresOn)> CreateAsync(string userId)
    {
        // 64 random bytes from a cryptographic generator: impossible to guess.
        string token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        DateTime expiresOn = DateTime.UtcNow.AddDays(_settings.RefreshTokenDays);

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = Hash(token),
            CreatedOn = DateTime.UtcNow,
            ExpiresOn = expiresOn
        });
        await _db.SaveChangesAsync();

        return (token, expiresOn);
    }

    // SHA-256 of the token as 64 hex characters (the format stored in RefreshTokens.TokenHash).
    public static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
