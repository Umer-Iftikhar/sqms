using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sqms.Core.Common;
using Sqms.Core.Data;
using Sqms.Core.Models;

namespace Sqms.Api.Auth;

// The result of a successful refresh: the user and their NEW refresh token.
public record RotatedToken(ApplicationUser User, string Token, DateTime ExpiresOn);

// Issues, rotates and revokes refresh tokens. The client uses a refresh token to get a
// new access token when the old one expires, without sending the password again.
// Only the SHA-256 hash is stored; the token itself is returned to the client once.
//
// Rotation: every refresh revokes the token that was used and issues a new one, linked
// through ReplacedByTokenHash. A refresh token therefore works only ONCE.
// Reuse detection: if a token that was already used comes back, someone copied it
// (or the real user is replaying an old one), so every newer token in that chain is
// revoked and that login session must log in again.
public class RefreshTokenService
{
    private readonly ApplicationDbContext _db;
    private readonly JwtSettings _settings;

    public RefreshTokenService(ApplicationDbContext db, IOptions<JwtSettings> settings)
    {
        _db = db;
        _settings = settings.Value;
    }

    // ---------- Create (login) ----------

    public async Task<(string Token, DateTime ExpiresOn)> CreateAsync(string userId)
    {
        string token = NewToken();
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

    // ---------- Rotate (refresh) ----------

    public async Task<ServiceResult<RotatedToken>> RotateAsync(string token)
    {
        DateTime now = DateTime.UtcNow;
        string hash = Hash(token);

        var existing = await _db.RefreshTokens.AsNoTracking()
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (existing == null)
        {
            return ServiceResult<RotatedToken>.Invalid("Invalid refresh token.");
        }

        // Revoked by logout (no successor): simply refuse it.
        if (existing.RevokedOn != null && existing.ReplacedByTokenHash == null)
        {
            return ServiceResult<RotatedToken>.Invalid("This refresh token has been revoked. Please log in again.");
        }

        // Already used for a refresh (has a successor): possible theft. Revoke the rest of the chain.
        if (existing.RevokedOn != null)
        {
            await RevokeChainAsync(existing.ReplacedByTokenHash, now);
            return ServiceResult<RotatedToken>.Invalid(
                "This refresh token has already been used. For safety this session was signed out; please log in again.");
        }

        if (existing.ExpiresOn <= now)
        {
            return ServiceResult<RotatedToken>.Invalid("The refresh token has expired. Please log in again.");
        }

        // A user deactivated by the admin cannot get new access tokens.
        if (!existing.User.IsActive)
        {
            await RevokeAsync(token, existing.UserId);
            return ServiceResult<RotatedToken>.Invalid("Your account has been deactivated. Please contact the admin.");
        }

        string newToken = NewToken();
        string newHash = Hash(newToken);
        DateTime newExpiresOn = now.AddDays(_settings.RefreshTokenDays);

        // Revoke the old token and add the new one together (all or nothing).
        await using var transaction = await _db.Database.BeginTransactionAsync();

        // "UPDATE ... WHERE RevokedOn IS NULL" is atomic in SQL Server: if two requests
        // send the same token at the same moment, only one of them can update the row.
        int updated = await _db.RefreshTokens
            .Where(t => t.Id == existing.Id && t.RevokedOn == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedOn, now)
                .SetProperty(t => t.ReplacedByTokenHash, newHash));

        if (updated == 0)
        {
            // The other request won: this one is a reuse of an already-rotated token.
            await transaction.RollbackAsync();
            var winner = await _db.RefreshTokens.AsNoTracking().FirstAsync(t => t.Id == existing.Id);
            await RevokeChainAsync(winner.ReplacedByTokenHash, now);
            return ServiceResult<RotatedToken>.Invalid(
                "This refresh token has already been used. For safety this session was signed out; please log in again.");
        }

        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = newHash,
            CreatedOn = now,
            ExpiresOn = newExpiresOn
        });
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult<RotatedToken>.Ok(new RotatedToken(existing.User, newToken, newExpiresOn));
    }

    // ---------- Revoke (logout) ----------

    // Revokes the token only if it belongs to this user and is still active.
    // Returns nothing on purpose: logout answers the same way for any token.
    public async Task RevokeAsync(string token, string userId)
    {
        string hash = Hash(token);
        await _db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.UserId == userId && t.RevokedOn == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedOn, DateTime.UtcNow));
    }

    // ---------- Helpers ----------

    // Follows ReplacedByTokenHash from a reused token to the newest one and revokes
    // every token in that chain that is still active.
    private async Task RevokeChainAsync(string? nextHash, DateTime now)
    {
        // The chain can only grow by one per refresh; the limit just guards against a loop.
        for (int i = 0; nextHash != null && i < 1000; i++)
        {
            var next = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == nextHash);
            if (next == null)
            {
                break;
            }
            if (next.RevokedOn == null)
            {
                next.RevokedOn = now;
            }
            nextHash = next.ReplacedByTokenHash;
        }
        await _db.SaveChangesAsync();
    }

    // 64 random bytes from a cryptographic generator: impossible to guess.
    private static string NewToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    // SHA-256 of the token as 64 hex characters (the format stored in RefreshTokens.TokenHash).
    public static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
