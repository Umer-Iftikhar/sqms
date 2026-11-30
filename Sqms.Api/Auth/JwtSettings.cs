using System.Text;

namespace Sqms.Api.Auth;

// The "Jwt" section of configuration. appsettings.json holds sample values;
// the real Key lives in user-secrets (dotnet user-secrets set "Jwt:Key" ... --project Sqms.Api).
public class JwtSettings
{
    public const string SectionName = "Jwt";

    // The public sample value from appsettings.json. Signing tokens with it would let
    // anyone who has read the repository forge tokens, so the Api refuses to start with it.
    public const string SampleKey = "sample-dev-key-replace-via-user-secrets-min-32-chars";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;

    public byte[] KeyBytes => Encoding.UTF8.GetBytes(Key);

    // Called once at startup: fail fast with a clear message instead of running insecurely.
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");
        }
        if (string.IsNullOrWhiteSpace(Key) || Key == SampleKey)
        {
            throw new InvalidOperationException(
                "Jwt:Key is missing or still the sample value. Set a real key with: " +
                "dotnet user-secrets set \"Jwt:Key\" \"<random 64+ characters>\" --project Sqms.Api");
        }
        // HMAC-SHA256 needs a key of at least 256 bits (32 bytes).
        if (KeyBytes.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Key must be at least 32 bytes long.");
        }
        if (AccessTokenMinutes <= 0 || RefreshTokenDays <= 0)
        {
            throw new InvalidOperationException("Jwt:AccessTokenMinutes and Jwt:RefreshTokenDays must be positive.");
        }
    }
}
