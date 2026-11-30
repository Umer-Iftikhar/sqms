# SQMS: working agreement

## Project
Student Query Management System for Visual Programming (CSC 313).
- Assignment 3: ASP.NET Core MVC (Identity, cookie auth)
- Assignment 4: Web API (Identity + JWT with refresh token rotation), tested in Postman
Due: 21 Dec 2026. Stack: .NET 11, EF Core 11, SQL Server (SqmsDB), Bootstrap 5.
Docs: SPEC.md (what), ARCHITECTURE.md (how), TASKS.md (order of work).

## Solution layout
Sqms.sln
- Sqms.Core : models, enums, ApplicationDbContext, migrations, seeder, services
- Sqms.Web  : MVC app (controllers, ViewModels, Views)
- Sqms.Api  : Web API (controllers, DTOs, JWT/refresh token logic)
Web and Api both reference Core. They never reference each other.

## How to work with me
- Do NOT write code until I give the workflow/pseudo code for that task or say "go".
- One task at a time from TASKS.md. Tell me when it is done; I tick it.
- If unsure about any detail, ask. Do not guess.
- This is graded in a viva: keep code simple, explicit and explainable. Comment
  non-obvious logic. No clever abstractions, no extra packages without asking.
- Explain each non-trivial design choice in 1-2 lines so I can defend it.

## Git rules
- Never add Co-Authored-By, Claude-Session, or "Generated with Claude Code"
  lines to commits, PR descriptions or code comments.
- Do not commit or push unless I ask. When I ask, use one small commit per task
  with a short imperative message.
- Never commit secrets, bin/, obj/ or .vs/.

## Conventions
- Names: PascalCase types/methods, camelCase locals, async methods end in Async.
- Read-only EF queries use AsNoTracking(). Queries that modify data load tracked entities.
- Controllers never return/accept entities: ViewModels in Web, DTOs in Api.
- Every POST/PUT checks ModelState. MVC forms use [ValidateAntiForgeryToken].
- All query access goes through QueryService with a CurrentUser. Someone else's
  query returns NotFound, never Forbid (so ids cannot be probed).
- Never show internal notes to students. Never return PasswordHash.
- No real secrets in source. appsettings.json holds sample values; real values
  go in user-secrets.
- Out of scope: SignalR, cookie auth in the API.

## Commands
dotnet build
dotnet ef migrations add <Name> --project Sqms.Core --startup-project Sqms.Web
dotnet ef database update --project Sqms.Core --startup-project Sqms.Web
dotnet run --project Sqms.Web
dotnet run --project Sqms.Api

## Done means
Builds, ModelState/ownership checks in place, works for each role, task ticked.