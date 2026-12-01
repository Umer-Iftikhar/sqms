# SQMS architecture

## 1. Projects
Sqms.Core (class library)
  Models/  Enums/  Data/ (ApplicationDbContext, Migrations, DbSeeder)
  Services/ (IQueryService, QueryService, CatalogService, AdminService,
             NotificationService [bonus])
  Common/  (CurrentUser, ServiceResult)
Sqms.Web (MVC)
  Controllers: Account, Queries (student), Staff, Admin
  ViewModels/, Views/ (one folder per controller, Shared/_Layout role menu)
Sqms.Api
  Api/Controllers: Auth, Queries
  Dtos/, Auth/ (TokenService, RefreshTokenService)

## 2. Data model (SqmsDB, defined in Core)
AspNetUsers (ApplicationUser): FullName, RegistrationNo, DepartmentId?, IsActive
Departments: Id, Name, Description
QueryCategories: Id, Name
Queries: Id, Title, Description, Status, Priority, CreatedOn, WasReopened,
         StudentId, CategoryId, DepartmentId?, AssignedStaffId?
QueryResponses: Id, QueryId, ResponderId, Message, IsInternalNote, CreatedOn
RefreshTokens (Assignment 4): Id, UserId, TokenHash, CreatedOn, ExpiresOn,
         RevokedOn?, ReplacedByTokenHash?
Notifications (bonus): Id, UserId, Message, QueryId, IsRead, CreatedOn
Delete behaviour: Restrict on Queries -> users/departments/categories (avoids
multiple cascade paths). Responses cascade with their Query.
Enums stored as int: QueryStatus (Submitted, Assigned, InProgress, Resolved,
Closed), QueryPriority (Low, Medium, High).

## 3. Service layer (the reuse point)
CurrentUser(UserId, Role, DepartmentId?) is built from claims by each host:
cookie claims in Web, JWT claims in Api.
Services return ServiceResult (Ok, NotFound, Forbidden, Invalid + message/data).
- Web maps results to views/redirects/TempData.
- Api maps results to Ok, NotFound, Forbid, BadRequest.
QueryService owns ALL business rules: visibility by role, ownership/department
checks, allowed status transitions, reopen-once, edit/delete only when Submitted,
internal-note filtering. Controllers stay thin.

## 4. Authentication
Web: ASP.NET Core Identity (AddIdentity), cookie auth, [Authorize(Roles=...)].
Api: AddIdentityCore + roles, JwtBearer as the default scheme (no cookies).
- Login: UserManager.CheckPasswordAsync + IsActive check -> access + refresh token.
- Access token: ~15 min; claims sub, email, role, departmentId.
- Refresh token: random 64 bytes, only SHA-256 hash stored, ~7 days.
- Rotation: each refresh revokes the old token, issues a new one, and records
  ReplacedByTokenHash. Reusing a revoked token revokes the user's whole chain.
- Logout: revokes the refresh token.
- Deactivated users are rejected at login and refresh. An existing access token
  stays valid until expiry (note in report).
Both apps share the same user store, so the same accounts work in both.

## 5. Configuration
ConnectionStrings:DefaultConnection (sample value in appsettings.json)
Jwt:Issuer, Jwt:Audience, Jwt:Key, Jwt:AccessTokenMinutes, Jwt:RefreshTokenDays
Seeder: roles, admin, departments, categories, demo staff/students, sample
queries + replies (so Postman has data).

## 6. Packages (confirm versions match .NET 11)
Core: EF Core SqlServer, Identity.EntityFrameworkCore
Web: EF Core Design/Tools (startup project for migrations)
Api: JwtBearer; Swagger/OpenAPI package (bonus, confirm which for .NET 10)

## 7. Reuse map
Reused as-is: models, DbContext, migrations, seeder, all services.
Web-only: ViewModels, Views, cookie login, antiforgery.
Api-only: DTOs, JWT/refresh logic, status-code mapping, Postman collection.