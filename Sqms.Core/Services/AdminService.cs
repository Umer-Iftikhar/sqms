using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sqms.Core.Common;
using Sqms.Core.Data;
using Sqms.Core.Models;

namespace Sqms.Core.Services;

// Read model for user lists: never exposes PasswordHash or other Identity internals.
public record UserSummary(string Id, string FullName, string Email, string RegistrationNo,
    string Role, int? DepartmentId, string? DepartmentName, bool IsActive);

// User management. Passwords are hashed by Identity's UserManager; we never touch
// PasswordHash ourselves.
public class AdminService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<UserSummary>> GetUsersAsync()
    {
        var users = await UserSummaries(onlyUserId: null).ToListAsync();
        // Sorted in memory: EF cannot translate OrderBy on a property of a record
        // built through its constructor. The user list is small, so this is cheap.
        return users.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToList();
    }

    public async Task<UserSummary?> GetUserAsync(string id)
    {
        return await UserSummaries(onlyUserId: id).FirstOrDefaultAsync();
    }

    // Joins users with their (single) role and department in one SQL query.
    // onlyUserId filters on the entity BEFORE the projection (EF can translate that;
    // a Where on the projected UserSummary it cannot).
    private IQueryable<UserSummary> UserSummaries(string? onlyUserId)
    {
        return from u in _db.Users.AsNoTracking()
               where onlyUserId == null || u.Id == onlyUserId
               join ur in _db.UserRoles on u.Id equals ur.UserId into userRoles
               from ur in userRoles.DefaultIfEmpty()
               join r in _db.Roles on ur.RoleId equals r.Id into roles
               from r in roles.DefaultIfEmpty()
               select new UserSummary(
                   u.Id,
                   u.FullName,
                   u.Email ?? string.Empty,
                   u.RegistrationNo,
                   r != null ? r.Name ?? string.Empty : string.Empty,
                   u.DepartmentId,
                   u.Department != null ? u.Department.Name : null,
                   u.IsActive);
    }

    // Used by admin "Add user" and by public student registration (role = Student).
    public async Task<ServiceResult<ApplicationUser>> CreateUserAsync(string fullName, string email,
        string registrationNo, string password, string role, int? departmentId)
    {
        var check = await ValidateRoleAndDepartmentAsync(role, departmentId);
        if (!check.Succeeded)
        {
            return ServiceResult<ApplicationUser>.Invalid(check.Message!);
        }

        var user = new ApplicationUser
        {
            UserName = email.Trim(),
            Email = email.Trim(),
            FullName = fullName.Trim(),
            RegistrationNo = registrationNo.Trim(),
            // Only staff belong to a department.
            DepartmentId = role == Roles.Staff ? departmentId : null,
            IsActive = true
        };

        var created = await _userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            return ServiceResult<ApplicationUser>.Invalid(JoinErrors(created));
        }

        await _userManager.AddToRoleAsync(user, role);
        return ServiceResult<ApplicationUser>.Ok(user);
    }

    public async Task<ServiceResult> UpdateUserAsync(string currentAdminId, string id, string fullName,
        string email, string registrationNo, string role, int? departmentId, bool isActive)
    {
        if (id == currentAdminId && (!isActive || role != Roles.Admin))
        {
            return ServiceResult.Invalid("You cannot deactivate yourself or remove your own Admin role.");
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return ServiceResult.NotFound();
        }

        var check = await ValidateRoleAndDepartmentAsync(role, departmentId);
        if (!check.Succeeded)
        {
            return check;
        }

        user.FullName = fullName.Trim();
        user.Email = email.Trim();
        user.UserName = email.Trim();
        user.RegistrationNo = registrationNo.Trim();
        user.DepartmentId = role == Roles.Staff ? departmentId : null;
        user.IsActive = isActive;

        var updated = await _userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            return ServiceResult.Invalid(JoinErrors(updated));
        }

        // Each user has exactly one role: replace it if it changed.
        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(role))
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, role);
        }

        // Role/department are stored in the login cookie. Changing the security
        // stamp makes the old cookie invalid, so the user has to log in again.
        await _userManager.UpdateSecurityStampAsync(user);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> SetActiveAsync(string currentAdminId, string id, bool isActive)
    {
        if (id == currentAdminId && !isActive)
        {
            return ServiceResult.Invalid("You cannot deactivate yourself.");
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null)
        {
            return ServiceResult.NotFound();
        }

        user.IsActive = isActive;
        await _userManager.UpdateAsync(user);
        // Signs a deactivated user out within the validation interval (see Web Program.cs).
        await _userManager.UpdateSecurityStampAsync(user);
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult> ValidateRoleAndDepartmentAsync(string role, int? departmentId)
    {
        if (!Roles.All.Contains(role))
        {
            return ServiceResult.Invalid("Role must be Admin, Staff or Student.");
        }
        if (role == Roles.Staff)
        {
            if (departmentId == null)
            {
                return ServiceResult.Invalid("Staff members must belong to a department.");
            }
            if (!await _db.Departments.AnyAsync(d => d.Id == departmentId))
            {
                return ServiceResult.Invalid("The selected department does not exist.");
            }
        }
        return ServiceResult.Ok();
    }

    private static string JoinErrors(IdentityResult result)
    {
        return string.Join(" ", result.Errors.Select(e => e.Description));
    }
}
