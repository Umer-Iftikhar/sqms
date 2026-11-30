using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Sqms.Core.Models;

namespace Sqms.Core.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<QueryCategory> QueryCategories => Set<QueryCategory>();
    public DbSet<Query> Queries => Set<Query>();
    public DbSet<QueryResponse> QueryResponses => Set<QueryResponse>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Names must be unique so the admin cannot create duplicates.
        modelBuilder.Entity<Department>().HasIndex(d => d.Name).IsUnique();
        modelBuilder.Entity<QueryCategory>().HasIndex(c => c.Name).IsUnique();

        // Restrict on all Query -> user/department/category FKs: a query can reach
        // ApplicationUser through three paths (Student, AssignedStaff, and via
        // QueryResponse.Responder), and SQL Server rejects multiple cascade paths
        // to the same table, so none of them cascade.
        modelBuilder.Entity<Query>(entity =>
        {
            entity.HasOne(q => q.Student)
                .WithMany()
                .HasForeignKey(q => q.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(q => q.AssignedStaff)
                .WithMany()
                .HasForeignKey(q => q.AssignedStaffId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(q => q.Category)
                .WithMany(c => c.Queries)
                .HasForeignKey(q => q.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(q => q.Department)
                .WithMany(d => d.Queries)
                .HasForeignKey(q => q.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Responses cascade with their own Query, but not with their Responder.
        modelBuilder.Entity<QueryResponse>(entity =>
        {
            entity.HasOne(r => r.Query)
                .WithMany(q => q.Responses)
                .HasForeignKey(r => r.QueryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.Responder)
                .WithMany()
                .HasForeignKey(r => r.ResponderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasOne(u => u.Department)
                .WithMany(d => d.StaffMembers)
                .HasForeignKey(u => u.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Refresh tokens (API, Assignment 4).
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            // Refresh looks a token up by its hash, and two tokens can never share one.
            entity.HasIndex(t => t.TokenHash).IsUnique();

            // A user's tokens are deleted with the user. This is the only path from
            // AspNetUsers to RefreshTokens, so there is no multiple-cascade-path problem.
            entity.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // IsActive is computed in C#, not stored.
            entity.Ignore(t => t.IsActive);
        });
    }
}
