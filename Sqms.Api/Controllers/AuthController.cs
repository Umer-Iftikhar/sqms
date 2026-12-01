using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Sqms.Api.Auth;
using Sqms.Api.Dtos.Auth;
using Sqms.Api.Infrastructure;
using Sqms.Core.Common;
using Sqms.Core.Models;

namespace Sqms.Api.Controllers;

// [ApiController] makes invalid request bodies return 400 (ValidationProblem) automatically,
// before the action runs, so ModelState is always checked for these POSTs.
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly TokenService _tokenService;
    private readonly RefreshTokenService _refreshTokenService;

    public AuthController(UserManager<ApplicationUser> userManager, TokenService tokenService,
        RefreshTokenService refreshTokenService)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _refreshTokenService = refreshTokenService;
    }

    // POST /api/auth/login  ->  200 tokens | 400 invalid body | 401 wrong credentials / inactive
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        // Same message for "no such email" and "wrong password" so emails cannot be probed
        // (same rule as the MVC login).
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return Unauthorized(Error(StatusCodes.Status401Unauthorized, "Invalid email or password."));
        }

        // Deactivated users are blocked even with the correct password.
        if (!user.IsActive)
        {
            return Unauthorized(Error(StatusCodes.Status401Unauthorized,
                "Your account has been deactivated. Please contact the admin."));
        }

        // Every SQMS user has exactly one role; it goes into the token.
        string? role = (await _userManager.GetRolesAsync(user)).FirstOrDefault();
        if (role == null)
        {
            return Unauthorized(Error(StatusCodes.Status401Unauthorized,
                "Your account has no role. Please contact the admin."));
        }

        var refresh = await _refreshTokenService.CreateAsync(user.Id);
        return Ok(BuildResponse(user, role, refresh.Token, refresh.ExpiresOn));
    }

    // POST /api/auth/refresh  ->  200 new tokens | 400 invalid body | 401 unknown, expired,
    //                             already used (reuse -> session revoked) or inactive user
    // No access token is needed: it has usually expired when the client calls this.
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshTokenRequest request)
    {
        var result = await _refreshTokenService.RotateAsync(request.RefreshToken);
        if (!result.Succeeded)
        {
            return Unauthorized(Error(StatusCodes.Status401Unauthorized, result.Message));
        }

        var rotated = result.Data!;

        // Role and department are read from the database again, so a change made by the
        // admin (new role, new department) is in the next access token.
        string? role = (await _userManager.GetRolesAsync(rotated.User)).FirstOrDefault();
        if (role == null)
        {
            return Unauthorized(Error(StatusCodes.Status401Unauthorized,
                "Your account has no role. Please contact the admin."));
        }

        return Ok(BuildResponse(rotated.User, role, rotated.Token, rotated.ExpiresOn));
    }

    // POST /api/auth/logout  ->  204 | 400 invalid body | 401 no/invalid access token
    // Revokes the caller's refresh token. Always 204 (even for an unknown or someone else's
    // token) so the answer reveals nothing. The access token cannot be revoked (it is not
    // stored); the client throws it away and it expires within AccessTokenMinutes.
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(RefreshTokenRequest request)
    {
        await _refreshTokenService.RevokeAsync(request.RefreshToken, User.ToCurrentUser().UserId);
        return NoContent();
    }

    // GET /api/auth/me  ->  200 who the access token belongs to | 401 no/invalid/expired token
    // Read from the token's claims only (no database call): a quick way to check a token works.
    [HttpGet("me")]
    [Authorize]
    public ActionResult<UserDto> Me()
    {
        var current = User.ToCurrentUser();
        return Ok(new UserDto
        {
            Id = current.UserId,
            FullName = User.FindFirst(JwtRegisteredClaimNames.Name)?.Value ?? string.Empty,
            Email = User.FindFirst(JwtRegisteredClaimNames.Email)?.Value ?? string.Empty,
            Role = current.Role,
            DepartmentId = current.DepartmentId
        });
    }

    // The error body: a ProblemDetails (status, title, traceId) made by the framework's factory,
    // so a client can read why it got 401. Passed to Unauthorized(...) above.
    private ProblemDetails Error(int statusCode, string? title)
    {
        return ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode: statusCode, title: title);
    }

    // Login and refresh answer with the same shape: a new access token plus the refresh token.
    private AuthResponse BuildResponse(ApplicationUser user, string role, string refreshToken, DateTime refreshExpiresOn)
    {
        var access = _tokenService.CreateAccessToken(user, role);
        return new AuthResponse
        {
            AccessToken = access.Token,
            AccessTokenExpiresOn = access.ExpiresOn,
            RefreshToken = refreshToken,
            RefreshTokenExpiresOn = refreshExpiresOn,
            User = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = role,
                DepartmentId = user.DepartmentId
            }
        };
    }
}
