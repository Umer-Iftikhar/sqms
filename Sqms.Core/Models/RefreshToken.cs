using System.ComponentModel.DataAnnotations;

namespace Sqms.Core.Models;

// A refresh token issued to an API user (Assignment 4).
// Only the SHA-256 hash of the token is stored: the token itself is sent to the
// client once and never saved, so a database leak cannot be used to log in.
// Rotation: every refresh revokes this row (RevokedOn) and records which new token
// replaced it (ReplacedByTokenHash). Using a revoked token again means it was stolen,
// so the whole chain of that user's tokens is revoked.
public class RefreshToken
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    // SHA-256 hash as 64 hex characters.
    [MaxLength(64)]
    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresOn { get; set; }

    // Set when the token is rotated, used at logout, or revoked after reuse.
    public DateTime? RevokedOn { get; set; }

    // Hash of the token that replaced this one during rotation (null if not rotated).
    [MaxLength(64)]
    public string? ReplacedByTokenHash { get; set; }

    // Usable only if not revoked and not expired. Not mapped to a column (computed in C#).
    public bool IsActive => RevokedOn == null && DateTime.UtcNow < ExpiresOn;
}
