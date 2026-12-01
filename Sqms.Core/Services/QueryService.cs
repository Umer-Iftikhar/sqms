using Microsoft.EntityFrameworkCore;
using Sqms.Core.Common;
using Sqms.Core.Data;
using Sqms.Core.Enums;
using Sqms.Core.Models;

namespace Sqms.Core.Services;

// One row of the "queries per department" dashboard table.
// DepartmentId is null for the "Unassigned" row. Open = Assigned or InProgress.
public record DepartmentCount(int? DepartmentId, string DepartmentName, int Total, int Open);

// ALL query rules live here so Web (MVC) and Api enforce exactly the same thing:
// - who can see which query (visibility),
// - who can change it and how (status transitions, reopen once, edit while Submitted),
// - internal notes are never returned to students.
// A query the caller may not see is reported as NotFound (never Forbidden),
// so a student cannot learn that query id 7 exists by guessing ids.
public class QueryService
{
    private readonly ApplicationDbContext _db;

    public QueryService(ApplicationDbContext db)
    {
        _db = db;
    }

    // ---------- Visibility ----------

    // Student: only own queries. Staff: only queries of their department.
    // Admin: everything. Any other/unknown role: nothing.
    private static IQueryable<Query> VisibleTo(IQueryable<Query> queries, CurrentUser user)
    {
        if (user.IsAdmin)
        {
            return queries;
        }

        if (user.IsStaff)
        {
            int? departmentId = user.DepartmentId;
            return queries.Where(q => departmentId != null && q.DepartmentId == departmentId);
        }

        if (user.IsStudent)
        {
            string studentId = user.UserId;
            return queries.Where(q => q.StudentId == studentId);
        }

        return queries.Where(q => false);
    }

    // ---------- Reads (AsNoTracking) ----------

    public async Task<List<Query>> GetListAsync(CurrentUser user, QueryStatus? status = null,
        QueryPriority? priority = null, int? departmentId = null)
    {
        var queries = VisibleTo(_db.Queries.AsNoTracking(), user);

        if (status.HasValue)
        {
            queries = queries.Where(q => q.Status == status.Value);
        }
        if (priority.HasValue)
        {
            queries = queries.Where(q => q.Priority == priority.Value);
        }
        if (departmentId.HasValue)
        {
            queries = queries.Where(q => q.DepartmentId == departmentId.Value);
        }

        return await queries
            .Include(q => q.Category)
            .Include(q => q.Department)
            .Include(q => q.Student)
            .Include(q => q.AssignedStaff)
            .OrderByDescending(q => q.CreatedOn)
            .ToListAsync();
    }

    public async Task<ServiceResult<Query>> GetDetailsAsync(CurrentUser user, int id)
    {
        // Students never receive internal notes: they are filtered out in the SQL
        // itself (filtered Include), not just hidden in the view.
        bool hideInternalNotes = !user.IsStaff && !user.IsAdmin;

        var query = await VisibleTo(_db.Queries.AsNoTracking(), user)
            .Include(q => q.Category)
            .Include(q => q.Department)
            .Include(q => q.Student)
            .Include(q => q.AssignedStaff)
            .Include(q => q.Responses
                    .Where(r => !hideInternalNotes || !r.IsInternalNote)
                    .OrderBy(r => r.CreatedOn))
                .ThenInclude(r => r.Responder)
            .FirstOrDefaultAsync(q => q.Id == id);

        return query == null ? ServiceResult<Query>.NotFound() : ServiceResult<Query>.Ok(query);
    }

    // ---------- Student: create / edit / delete ----------

    public async Task<ServiceResult<Query>> CreateAsync(CurrentUser user, string title, string description,
        int categoryId, QueryPriority priority)
    {
        if (!user.IsStudent)
        {
            return ServiceResult<Query>.Forbidden("Only students can submit queries.");
        }
        if (!Enum.IsDefined(priority))
        {
            return ServiceResult<Query>.Invalid("Priority must be Low, Medium or High.");
        }
        if (!await _db.QueryCategories.AnyAsync(c => c.Id == categoryId))
        {
            return ServiceResult<Query>.Invalid("The selected category does not exist.");
        }

        var query = new Query
        {
            Title = title.Trim(),
            Description = description.Trim(),
            CategoryId = categoryId,
            Priority = priority,
            Status = QueryStatus.Submitted,
            StudentId = user.UserId,
            CreatedOn = DateTime.UtcNow
        };

        _db.Queries.Add(query);
        await _db.SaveChangesAsync();
        return ServiceResult<Query>.Ok(query);
    }

    public async Task<ServiceResult> UpdateAsync(CurrentUser user, int id, string title, string description,
        int categoryId, QueryPriority priority)
    {
        var query = await VisibleTo(_db.Queries, user).FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return ServiceResult.NotFound();
        }
        if (!user.IsStudent)
        {
            return ServiceResult.Forbidden("Only the student who submitted the query can edit it.");
        }
        if (query.Status != QueryStatus.Submitted)
        {
            return ServiceResult.Invalid("A query can only be edited while it is Submitted.");
        }
        if (!Enum.IsDefined(priority))
        {
            return ServiceResult.Invalid("Priority must be Low, Medium or High.");
        }
        if (!await _db.QueryCategories.AnyAsync(c => c.Id == categoryId))
        {
            return ServiceResult.Invalid("The selected category does not exist.");
        }

        query.Title = title.Trim();
        query.Description = description.Trim();
        query.CategoryId = categoryId;
        query.Priority = priority;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // Student: own query, only while Submitted. Admin: any query (API DELETE).
    public async Task<ServiceResult> DeleteAsync(CurrentUser user, int id)
    {
        var query = await VisibleTo(_db.Queries, user).FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return ServiceResult.NotFound();
        }
        if (user.IsStaff)
        {
            return ServiceResult.Forbidden("Staff cannot delete queries.");
        }
        if (user.IsStudent && query.Status != QueryStatus.Submitted)
        {
            return ServiceResult.Invalid("A query can only be deleted while it is Submitted.");
        }

        // Responses are removed by the cascade delete configured in ApplicationDbContext.
        _db.Queries.Remove(query);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- Conversation ----------

    // Owner student and staff of the query's department can reply.
    // Only staff may mark a reply as an internal note.
    public async Task<ServiceResult<QueryResponse>> AddResponseAsync(CurrentUser user, int id, string message,
        bool isInternalNote)
    {
        var query = await VisibleTo(_db.Queries, user).FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return ServiceResult<QueryResponse>.NotFound();
        }
        if (user.IsAdmin)
        {
            return ServiceResult<QueryResponse>.Forbidden("Only the student or department staff can reply.");
        }
        if (query.Status == QueryStatus.Closed)
        {
            return ServiceResult<QueryResponse>.Invalid("Replies are not allowed on a Closed query.");
        }
        if (isInternalNote && !user.IsStaff)
        {
            return ServiceResult<QueryResponse>.Invalid("Only staff can add internal notes.");
        }

        var response = new QueryResponse
        {
            QueryId = query.Id,
            ResponderId = user.UserId,
            Message = message.Trim(),
            IsInternalNote = isInternalNote,
            CreatedOn = DateTime.UtcNow
        };

        _db.QueryResponses.Add(response);
        await _db.SaveChangesAsync();
        return ServiceResult<QueryResponse>.Ok(response);
    }

    // ---------- Status changes ----------

    // Allowed transitions (SPEC 2):
    //   Staff:   Assigned -> InProgress, InProgress -> Resolved
    //   Student: Resolved -> Closed, Resolved -> InProgress (reopen, once only)
    //   Admin:   any open query -> Closed, plus the staff transitions
    //   Submitted -> Assigned happens only through AssignAsync (needs a department).
    public async Task<ServiceResult> ChangeStatusAsync(CurrentUser user, int id, QueryStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
        {
            return ServiceResult.Invalid("Status must be Submitted, Assigned, InProgress, Resolved or Closed.");
        }

        var query = await VisibleTo(_db.Queries, user).FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return ServiceResult.NotFound();
        }

        QueryStatus current = query.Status;
        if (current == newStatus)
        {
            return ServiceResult.Invalid($"The query is already {current}.");
        }
        if (current == QueryStatus.Closed)
        {
            return ServiceResult.Invalid("A Closed query cannot change status.");
        }

        bool isStaffTransition =
            (current == QueryStatus.Assigned && newStatus == QueryStatus.InProgress) ||
            (current == QueryStatus.InProgress && newStatus == QueryStatus.Resolved);

        if (user.IsStudent)
        {
            if (current == QueryStatus.Resolved && newStatus == QueryStatus.Closed)
            {
                query.Status = QueryStatus.Closed;
            }
            else if (current == QueryStatus.Resolved && newStatus == QueryStatus.InProgress)
            {
                if (query.WasReopened)
                {
                    return ServiceResult.Invalid("This query has already been reopened once.");
                }
                query.Status = QueryStatus.InProgress;
                query.WasReopened = true;
            }
            else
            {
                return ServiceResult.Invalid("You can only close or reopen a Resolved query.");
            }
        }
        else if (user.IsStaff)
        {
            if (!isStaffTransition)
            {
                return ServiceResult.Invalid(
                    $"Staff can only move Assigned -> InProgress or InProgress -> Resolved (not {current} -> {newStatus}).");
            }
            query.Status = newStatus;
            // The staff member who starts working on the query becomes its handler.
            if (newStatus == QueryStatus.InProgress)
            {
                query.AssignedStaffId = user.UserId;
            }
        }
        else if (user.IsAdmin)
        {
            if (newStatus == QueryStatus.Closed || isStaffTransition)
            {
                query.Status = newStatus;
            }
            else if (newStatus == QueryStatus.Assigned)
            {
                return ServiceResult.Invalid("Assign a department to move a query to Assigned.");
            }
            else
            {
                return ServiceResult.Invalid($"Transition {current} -> {newStatus} is not allowed.");
            }
        }
        else
        {
            return ServiceResult.NotFound();
        }

        // Tell the student, unless the student made the change themselves (close/reopen).
        if (!user.IsStudent)
        {
            AddStatusNotification(query);
        }

        // One SaveChanges: the status change and its notification are stored together.
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // Admin assigns (Submitted -> Assigned) or reassigns a query to a department.
    // Draft rule (SPEC 2): reassigning clears the staff handler and resets status to Assigned.
    public async Task<ServiceResult> AssignAsync(CurrentUser user, int id, int departmentId)
    {
        if (!user.IsAdmin)
        {
            return ServiceResult.Forbidden("Only an admin can assign queries.");
        }

        var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id);
        if (query == null)
        {
            return ServiceResult.NotFound();
        }
        if (query.Status == QueryStatus.Closed)
        {
            return ServiceResult.Invalid("A Closed query cannot be reassigned.");
        }
        if (!await _db.Departments.AnyAsync(d => d.Id == departmentId))
        {
            return ServiceResult.Invalid("The selected department does not exist.");
        }
        if (query.DepartmentId == departmentId)
        {
            return ServiceResult.Invalid("The query is already assigned to this department.");
        }

        query.DepartmentId = departmentId;
        query.AssignedStaffId = null;
        query.Status = QueryStatus.Assigned;
        AddStatusNotification(query);
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    // ---------- Notifications (bonus) ----------

    // Adds (but does not save) a notification for the query's student about its new status.
    // The caller's SaveChangesAsync stores it in the same transaction as the status change.
    private void AddStatusNotification(Query query)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = query.StudentId,
            QueryId = query.Id,
            Message = $"Your query \"{query.Title}\" is now {query.Status}.",
            CreatedOn = DateTime.UtcNow
        });
    }

    // ---------- Counts (dashboards) ----------

    // Number of visible queries per status; every status is present (0 if none).
    public async Task<Dictionary<QueryStatus, int>> GetStatusCountsAsync(CurrentUser user)
    {
        var grouped = await VisibleTo(_db.Queries.AsNoTracking(), user)
            .GroupBy(q => q.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var result = new Dictionary<QueryStatus, int>();
        foreach (QueryStatus status in Enum.GetValues<QueryStatus>())
        {
            result[status] = grouped.FirstOrDefault(g => g.Status == status)?.Count ?? 0;
        }
        return result;
    }

    // Admin dashboard: queries per department (unassigned queries counted separately).
    // One SQL query for the departments: both counts become COUNT sub-queries.
    public async Task<List<DepartmentCount>> GetDepartmentCountsAsync()
    {
        var counts = await _db.Departments.AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentCount(
                d.Id,
                d.Name,
                d.Queries.Count,
                d.Queries.Count(q => q.Status == QueryStatus.Assigned || q.Status == QueryStatus.InProgress)))
            .ToListAsync();

        // A query has no department while Submitted, or if the admin closed it before
        // assigning it. Neither is "open" (Assigned/InProgress), so Open is 0 here.
        int unassigned = await _db.Queries.AsNoTracking().CountAsync(q => q.DepartmentId == null);
        counts.Add(new DepartmentCount(null, "Unassigned", unassigned, 0));
        return counts;
    }

    // "Open" = still needs work: Assigned or InProgress.
    public async Task<int> GetOpenCountAsync(CurrentUser user)
    {
        return await VisibleTo(_db.Queries.AsNoTracking(), user)
            .CountAsync(q => q.Status == QueryStatus.Assigned || q.Status == QueryStatus.InProgress);
    }
}
