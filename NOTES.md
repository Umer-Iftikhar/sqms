# Notes on ambiguous decisions and blockers

Decisions picked without stopping to ask, since CLAUDE.md/SPEC.md/ARCHITECTURE.md
left them open. Recorded here so they're easy to revisit or override.

## Package versions
CLAUDE.md/ARCHITECTURE.md say ".NET 10, EF Core 10" but also, in one line, say
"confirm versions match .NET 11" (ARCHITECTURE section 6) and CLAUDE.md's due
date was removed in an uncommitted edit. The installed SDKs are 8.0.428,
10.0.301, 10.0.402 — no .NET 11 SDK is present, and the latest NuGet packages
for EF Core/Identity/JwtBearer resolved to 11.0.0, which targets net11.0 and
is incompatible with net10.0 projects. Picked: target net10.0 everywhere and
pin all Microsoft.EntityFrameworkCore.*, Microsoft.AspNetCore.Identity.* and
Microsoft.AspNetCore.Authentication.JwtBearer packages to 10.0.15 (latest
10.x). If .NET 11 is actually required, re-run `dotnet add package <name>`
without `-v` once an 11-targeted SDK is installed.

## Solution/project templates
- `dotnet new sln` on this SDK produces `Sqms.slnx` (the new XML solution
  format), not `Sqms.sln`. Functionally identical; `dotnet build`/`dotnet ef`
  pick it up automatically. CLAUDE.md's "Commands" section still says
  `Sqms.sln` — same commands work against the slnx either way.
- Sqms.Api was created with `--use-controllers` so it has a Controllers/
  folder ([ApiController] style) instead of minimal APIs, matching
  ARCHITECTURE's "Api/Controllers: Auth, Queries" layout.
- Sqms.Web was created with the `mvc` template (not `webapp`/Razor Pages),
  matching "ASP.NET Core MVC" in CLAUDE.md.

## Task 4/5 split
TASKS.md lists "Enums and models" and "ApplicationUser + ApplicationDbContext"
as two separate checklist lines, but Query.Student/AssignedStaff navigation
properties need the ApplicationUser class to exist to compile. Wrote
ApplicationUser.cs as part of task 4's model set instead of deferring it to
task 5, then wrote the DbContext for task 5 as originally scoped.

## Delete behavior not specified in ARCHITECTURE.md
ARCHITECTURE section 2 only says "Restrict on Queries -> users/departments/
categories" and "Responses cascade with their Query." Two gaps filled:
- QueryResponse.ResponderId -> ApplicationUser: set Restrict (not specified).
  Reason: ApplicationUser is already reachable from Query via two paths
  (Student, AssignedStaff); adding a third cascade path from QueryResponse
  would still hit the documented "avoids multiple cascade paths" problem.
- ApplicationUser.DepartmentId -> Department: set Restrict (not specified,
  and this FK is optional so EF's default would be ClientSetNull/SetNull,
  not cascade). Reason: SPEC says department delete should be blocked "if
  used" (which includes staff currently assigned to it); enforcing Restrict
  at the DB level backs up that business rule instead of silently nulling
  staff.DepartmentId out from under an admin.

## dotnet test
No test project exists yet - TASKS.md has no task that creates one, and
SPEC.md's testing story is Postman (API) + manual per-role walkthrough (MVC),
not automated unit tests. `dotnet test` on the solution currently finds
nothing to run (no error, no test projects). Leaving it that way unless a
task later asks for a test project explicitly.

## Progress-report Word documents
Generated `Assignment-No-3-Progress-Report.docx` and `Assignment-No-4-Progress-Report.docx`
in the project root, one per assignment, following the exact "Deliverables" report
sections from each assignment brief (Assignment-No-3-...docx section 10,
Assignment-No-4-...docx section 8). Only genuinely-true content is filled in
(task status, the real data model/table descriptions, real problems hit so
far); sections that depend on later phases (screenshots per role, ER diagram
image, Postman results table) are explicitly marked Pending rather than
faked, since almost nothing beyond solution/model scaffolding exists yet.
Left both out of git, same as the two original assignment docx files the
user placed in the folder (git status showed those as untracked, not
ignored) - re-run the generator and overwrite as phases complete.

## Blockers
None for tasks 1-5. The full SQL Server service (MSSQLSERVER) is stopped on
this machine, but `sqllocaldb info` shows an `MSSQLLocalDB` instance is
available, which is what the sample connection string in appsettings.json
targets - so task 6 (first migration + `database update`) should still be
able to run against `(localdb)\mssqllocaldb` when it comes up.
