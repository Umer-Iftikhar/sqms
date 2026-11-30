using Microsoft.EntityFrameworkCore;
using Sqms.Core.Common;
using Sqms.Core.Data;
using Sqms.Core.Models;

namespace Sqms.Core.Services;

// Rows for the admin lists: how much each department/category is used, so the
// admin can see why Delete is blocked.
public record DepartmentUsage(int Id, string Name, string? Description, int QueryCount, int StaffCount);
public record CategoryUsage(int Id, string Name, int QueryCount);

// Departments and query categories (admin CRUD + dropdown lists).
// A department/category that is still used cannot be deleted (SPEC 3); the
// database would refuse anyway because of the Restrict delete rule.
public class CatalogService
{
    private readonly ApplicationDbContext _db;

    public CatalogService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Departments ----------

    public async Task<List<Department>> GetDepartmentsAsync()
    {
        return await _db.Departments.AsNoTracking().OrderBy(d => d.Name).ToListAsync();
    }

    // One SQL query: the counts become COUNT sub-queries.
    public async Task<List<DepartmentUsage>> GetDepartmentUsageAsync()
    {
        return await _db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentUsage(d.Id, d.Name, d.Description, d.Queries.Count, d.StaffMembers.Count))
            .ToListAsync();
    }

    public async Task<Department?> GetDepartmentAsync(int id)
    {
        return await _db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
    }

    public async Task<ServiceResult> CreateDepartmentAsync(string name, string? description)
    {
        name = name.Trim();
        if (await _db.Departments.AnyAsync(d => d.Name == name))
        {
            return ServiceResult.Invalid("A department with this name already exists.");
        }

        _db.Departments.Add(new Department { Name = name, Description = description?.Trim() });
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateDepartmentAsync(int id, string name, string? description)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
        if (department == null)
        {
            return ServiceResult.NotFound();
        }

        name = name.Trim();
        if (await _db.Departments.AnyAsync(d => d.Name == name && d.Id != id))
        {
            return ServiceResult.Invalid("A department with this name already exists.");
        }

        department.Name = name;
        department.Description = description?.Trim();
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteDepartmentAsync(int id)
    {
        var department = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
        if (department == null)
        {
            return ServiceResult.NotFound();
        }
        if (await _db.Queries.AnyAsync(q => q.DepartmentId == id))
        {
            return ServiceResult.Invalid("This department has queries and cannot be deleted.");
        }
        if (await _db.Users.AnyAsync(u => u.DepartmentId == id))
        {
            return ServiceResult.Invalid("This department has staff members and cannot be deleted.");
        }

        _db.Departments.Remove(department);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- Categories ----------

    public async Task<List<QueryCategory>> GetCategoriesAsync()
    {
        return await _db.QueryCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
    }

    public async Task<List<CategoryUsage>> GetCategoryUsageAsync()
    {
        return await _db.QueryCategories.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryUsage(c.Id, c.Name, c.Queries.Count))
            .ToListAsync();
    }

    public async Task<QueryCategory?> GetCategoryAsync(int id)
    {
        return await _db.QueryCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ServiceResult> CreateCategoryAsync(string name)
    {
        name = name.Trim();
        if (await _db.QueryCategories.AnyAsync(c => c.Name == name))
        {
            return ServiceResult.Invalid("A category with this name already exists.");
        }

        _db.QueryCategories.Add(new QueryCategory { Name = name });
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateCategoryAsync(int id, string name)
    {
        var category = await _db.QueryCategories.FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
        {
            return ServiceResult.NotFound();
        }

        name = name.Trim();
        if (await _db.QueryCategories.AnyAsync(c => c.Name == name && c.Id != id))
        {
            return ServiceResult.Invalid("A category with this name already exists.");
        }

        category.Name = name;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteCategoryAsync(int id)
    {
        var category = await _db.QueryCategories.FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
        {
            return ServiceResult.NotFound();
        }
        if (await _db.Queries.AnyAsync(q => q.CategoryId == id))
        {
            return ServiceResult.Invalid("This category is used by queries and cannot be deleted.");
        }

        _db.QueryCategories.Remove(category);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
