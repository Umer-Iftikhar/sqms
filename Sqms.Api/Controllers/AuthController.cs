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
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
        }

        // Deactivated users are blocked even with the correct password.
        if (!user.IsActive)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "Your account has been deactivated. Please contact the admin.");
        }

        // Every SQMS user has exactly one role; it goes into the token.
        string? role = (await _userManager.GetRolesAsync(user)).FirstOrDefault();
        if (role == null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                title: "Your account has no role. Please contact the admin.");
        }

        var access = _tokenService.CreateAccessToken(user, role);
        var refresh = await _refreshTokenService.CreateAsync(user.Id);

        return Ok(new AuthResponse
        {
            AccessToken = access.Token,
            AccessTokenExpiresOn = access.ExpiresOn,
            RefreshToken = refresh.Token,
            RefreshTokenExpiresOn = refresh.ExpiresOn,
            User = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = role,
                DepartmentId = user.DepartmentId
            }
        });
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
}
