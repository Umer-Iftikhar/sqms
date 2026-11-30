using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sqms.Core.Common;
using Sqms.Core.Enums;
using Sqms.Core.Models;

namespace Sqms.Core.Data;

// Fills SqmsDB with roles, the admin account, departments, categories, demo users
// and sample queries, so every role can be demonstrated (and Postman has data).
// Safe to run on every start: it only adds what is missing.
// Run `dotnet ef database update` first so the tables exist.
public static class DbSeeder
{
    // DEMO ONLY: fallback password for the seeded accounts when the host does not
    // configure one. Documented in the report so the examiner can log in.
    // A different password can be set without changing code:
    //   dotnet user-secrets set "Seed:DemoPassword" "<password>" --project Sqms.Web
    public const string DefaultDemoPassword = "Pass@123";

    // demoPassword comes from the host's configuration ("Seed:DemoPassword"); the host
    // passes it in, so Core does not depend on configuration. It is only used when a
    // seed user is first created; existing accounts keep their current password.
    public static async Task SeedAsync(IServiceProvider services, string? demoPassword = null)
    {
        string password = string.IsNullOrWhiteSpace(demoPassword) ? DefaultDemoPassword : demoPassword;

        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Roles
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Departments and categories
        string[] departmentNames = { "Computer Science", "Examinations", "Accounts", "Student Affairs" };
        foreach (var name in departmentNames)
        {
            if (!await db.Departments.AnyAsync(d => d.Name == name))
            {
                db.Departments.Add(new Department { Name = name, Description = $"{name} office" });
            }
        }

        string[] categoryNames = { "Academic", "Examination", "Fee and Finance", "Hostel", "Other" };
        foreach (var name in categoryNames)
        {
            if (!await db.QueryCategories.AnyAsync(c => c.Name == name))
            {
                db.QueryCategories.Add(new QueryCategory { Name = name });
            }
        }
        await db.SaveChangesAsync();

        int csId = (await db.Departments.FirstAsync(d => d.Name == "Computer Science")).Id;
        int examsId = (await db.Departments.FirstAsync(d => d.Name == "Examinations")).Id;

        // 3. Users (one admin, two staff in different departments, two students)
        var admin = await EnsureUserAsync(userManager, password, "admin@sqms.local", "System Admin", "", Roles.Admin, null);
        var csStaff = await EnsureUserAsync(userManager, password, "cs.staff@sqms.local", "Ahmed Khan", "", Roles.Staff, csId);
        var examStaff = await EnsureUserAsync(userManager, password, "exam.staff@sqms.local", "Ayesha Malik", "", Roles.Staff, examsId);
        var ali = await EnsureUserAsync(userManager, password, "ali@sqms.local", "Ali Raza", "FA23-BCS-001", Roles.Student, null);
        var sara = await EnsureUserAsync(userManager, password, "sara@sqms.local", "Sara Ahmed", "FA23-BCS-002", Roles.Student, null);

        // 4. Sample queries in different statuses (only on an empty database)
        if (await db.Queries.AnyAsync())
        {
            return;
        }

        int academicId = (await db.QueryCategories.FirstAsync(c => c.Name == "Academic")).Id;
        int examCategoryId = (await db.QueryCategories.FirstAsync(c => c.Name == "Examination")).Id;
        int feeId = (await db.QueryCategories.FirstAsync(c => c.Name == "Fee and Finance")).Id;
        var now = DateTime.UtcNow;

        var submitted = new Query
        {
            Title = "Fee challan not generated",
            Description = "My fee challan for this semester is not showing on the portal.",
            CategoryId = feeId, Priority = QueryPriority.High, Status = QueryStatus.Submitted,
            StudentId = ali.Id, CreatedOn = now.AddDays(-1)
        };

        var assigned = new Query
        {
            Title = "Course registration issue",
            Description = "I cannot register for CSC 313 Visual Programming.",
            CategoryId = academicId, Priority = QueryPriority.Medium, Status = QueryStatus.Assigned,
            StudentId = ali.Id, DepartmentId = csId, CreatedOn = now.AddDays(-3)
        };

        var inProgress = new Query
        {
            Title = "Mid-term result missing",
            Description = "My mid-term marks for CSC 313 are not uploaded.",
            CategoryId = examCategoryId, Priority = QueryPriority.High, Status = QueryStatus.InProgress,
            StudentId = sara.Id, DepartmentId = examsId, AssignedStaffId = examStaff.Id, CreatedOn = now.AddDays(-5)
        };

        var resolved = new Query
        {
            Title = "Lab access card",
            Description = "My lab access card stopped working.",
            CategoryId = academicId, Priority = QueryPriority.Low, Status = QueryStatus.Resolved,
            StudentId = sara.Id, DepartmentId = csId, AssignedStaffId = csStaff.Id, CreatedOn = now.AddDays(-7)
        };

        db.Queries.AddRange(submitted, assigned, inProgress, resolved);
        await db.SaveChangesAsync();

        db.QueryResponses.AddRange(
            new QueryResponse { QueryId = inProgress.Id, ResponderId = examStaff.Id,
                Message = "We are checking with the course instructor.", CreatedOn = now.AddDays(-4) },
            new QueryResponse { QueryId = inProgress.Id, ResponderId = examStaff.Id, IsInternalNote = true,
                Message = "Instructor has not submitted the award list yet.", CreatedOn = now.AddDays(-4) },
            new QueryResponse { QueryId = inProgress.Id, ResponderId = sara.Id,
                Message = "Thank you, please update me.", CreatedOn = now.AddDays(-3) },
            new QueryResponse { QueryId = resolved.Id, ResponderId = csStaff.Id,
                Message = "Your card has been re-activated. Please try again.", CreatedOn = now.AddDays(-6) });
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager,
        string password, string email, string fullName, string registrationNo, string role, int? departmentId)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user != null)
        {
            return user;
        }

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            RegistrationNo = registrationNo,
            DepartmentId = departmentId,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Seeding {email} failed: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
