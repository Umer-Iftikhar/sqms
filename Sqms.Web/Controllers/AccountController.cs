using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sqms.Core.Common;
using Sqms.Core.Models;
using Sqms.Core.Services;
using Sqms.Web.ViewModels.Account;

namespace Sqms.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AdminService _adminService;

    public AccountController(UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager, AdminService adminService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _adminService = adminService;
    }

    // ---------- Register (students only) ----------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Role is fixed to Student here, so nobody can register themselves as staff/admin.
        var result = await _adminService.CreateUserAsync(model.FullName, model.Email,
            model.RegistrationNo, model.Password, Roles.Student, departmentId: null);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message!);
            return View(model);
        }

        await _signInManager.SignInAsync(result.Data!, isPersistent: false);
        TempData["Success"] = "Registration successful. Welcome to SQMS!";
        return RedirectToAction("Index", "Home");
    }

    // ---------- Login / Logout ----------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Same message for "no such email" and "wrong password" so emails cannot be probed.
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, model.Password))
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        // Deactivated users are blocked even with the correct password.
        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact the admin.");
            return View(model);
        }

        await _signInManager.SignInAsync(user, model.RememberMe);

        // Only redirect to local URLs (prevents open-redirect attacks via ?returnUrl=).
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }
        return RedirectToAction("Index", "Home");
    }

    // No ModelState check: Logout takes no input at all. POST + antiforgery so another
    // site cannot log the user out with a hidden link or image.
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Login");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
