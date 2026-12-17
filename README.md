# Student Query Management System (SQMS)

Visual Programming (CSC 313), Bahria University Islamabad, BSE 5A. Instructor: Ms. Raheela.

| Name | Registration No. |
|---|---|
| Umer Iftikhar | 09-131242-089 |
| Qasim Abdul Qadeer | 09-131242-075 |

SQMS lets students submit queries to university departments, lets staff answer them, and lets an admin manage users, departments, categories and routing.
The solution contains two applications that share one database and one set of business rules:

- **Assignment 3: `Sqms.Web`**, an ASP.NET Core MVC app (ASP.NET Core Identity, cookie authentication).
- **Assignment 4: `Sqms.Api`**, an ASP.NET Core Web API (Identity + JWT with refresh-token rotation), tested in Postman.

## Requirements

- .NET 10 SDK (`dotnet --version` should show 10.x)
- SQL Server LocalDB (installed with Visual Studio, or the SQL Server Express LocalDB installer)
- `dotnet-ef` tool for migrations: `dotnet tool install --global dotnet-ef`
- Postman (only to test the API)

## Solution structure

```
Sqms.slnx
|-- Sqms.Core   class library: models, enums, ApplicationDbContext, migrations,
|               DbSeeder, services (QueryService, AdminService, CatalogService,
|               NotificationService), CurrentUser, ServiceResult
|-- Sqms.Web    MVC app: controllers, ViewModels, Razor views, ViewComponent
`-- Sqms.Api    Web API: controllers, DTOs, TokenService, RefreshTokenService
```

`Sqms.Web` and `Sqms.Api` reference `Sqms.Core` only, never each other.
All business rules (visibility, ownership, status transitions, reopen-once, internal notes) live in `Sqms.Core/Services`, so the MVC app and the API behave the same way.
Data access uses Entity Framework Core 10 with the SQL Server provider.

## Setup

1. **Connection string.** Both apps use the same database, `SqmsDB`, on LocalDB:
   `Server=(localdb)\mssqllocaldb;Database=SqmsDB;Trusted_Connection=True`
   (`appsettings.json` in `Sqms.Web` and `Sqms.Api`). Change it if you use another server.

2. **Create the database.** Run from the solution folder:

   ```
   dotnet ef database update --project Sqms.Core --startup-project Sqms.Web
   ```

3. **JWT key (API only).** `Sqms.Api/appsettings.json` holds a sample key. The API refuses to start with the sample key, so set your own (32 characters or more):

   ```
   dotnet user-secrets set "Jwt:Key" "<your-own-long-random-key>" --project Sqms.Api
   ```

4. **Seed data.** The first start of either app creates the roles, 4 departments, 5 categories, 5 demo users and 4 sample queries. It only adds what is missing, so it is safe to start repeatedly.

## Run

```
dotnet run --project Sqms.Web      # MVC:  http://localhost:5165
dotnet run --project Sqms.Api      # API:  http://localhost:5253   (Swagger: /swagger)
```

Both apps can run at the same time. HTTPS profiles are also available (`https://localhost:7049` for Web, `https://localhost:7140` for Api).

## Demo accounts

Password for all accounts: **`Pass@123`** (demo only; override with the `Seed:DemoPassword` user-secret before the first run).

| Email | Role | Department |
|---|---|---|
| admin@sqms.local | Admin | none |
| cs.staff@sqms.local | Staff | Computer Science |
| exam.staff@sqms.local | Staff | Examinations |
| ali@sqms.local | Student | none |
| sara@sqms.local | Student | none |

New students can register themselves on the Register page. Staff and admin accounts are created by an admin.

## Query lifecycle

```
Submitted -> Assigned -> InProgress -> Resolved -> Closed
```

| Who | Allowed |
|---|---|
| Student | Create; edit and delete only while Submitted; reply while not Closed; Resolved -> Closed; Resolved -> InProgress (reopen, **once only**) |
| Staff | See and work only their own department's queries: Assigned -> InProgress, InProgress -> Resolved; reply; internal notes |
| Admin | Assign or reassign a department (Submitted -> Assigned); close any open query; delete any query (API) |

A student only ever sees their own queries. A query the caller may not see returns **404, not 403**, so query ids cannot be probed.

## Assignment 3: MVC features

- **Auth:** student-only registration, login by email, Identity password hashing, seeded admin, role-based `[Authorize]`, deactivated users blocked, role-based menu.
- **Student:** create a query (title, category, description, priority); my-queries list; details with conversation; follow-up replies; close; reopen once; edit and delete while Submitted.
- **Staff:** department query list with status and priority filters; reply; internal notes (hidden from students); start and resolve buttons; open-query count on the home page.
- **Admin:** user management (add, edit, activate or deactivate, assign staff to a department); department and category CRUD (delete blocked while in use); all queries with filters; assign and reassign; dashboard with counts per status and per department.
- **Validation and security:** data annotations on every ViewModel, `ModelState` checked on every POST, antiforgery token on every form post, ownership and department checks in the service layer.
- **Bonus:** dashboard charts (Chart.js, served locally), in-app notifications with a navbar unread badge (stored in the database, no SignalR).

## Assignment 4: API

Base URL: `http://localhost:5253`. Errors are returned as ProblemDetails JSON. The API never redirects: it answers 401 or 403.

| Endpoint | Verb | Roles | Success | Failures |
|---|---|---|---|---|
| `/api/auth/login` | POST | anonymous | 200 | 400, 401 |
| `/api/auth/refresh` | POST | anonymous | 200 | 400, 401 |
| `/api/auth/logout` | POST | any logged-in user | 204 | 400, 401 |
| `/api/auth/me` | GET | any logged-in user | 200 | 401 |
| `/api/queries` | GET | Staff, Admin | 200 | 401, 403 |
| `/api/queries/status-counts` | GET | see Swagger | 200 | 401, 403 |
| `/api/queries/{id}` | GET | owner Student, Staff (own department), Admin | 200 | 401, 404 |
| `/api/queries` | POST | Student | 201 | 400, 401, 403 |
| `/api/queries/{id}/status` | PUT | Staff (own department), Admin | 204 | 400, 401, 403, 404 |
| `/api/queries/{id}/responses` | POST | owner Student, Staff (own department) | 201 | 400, 401, 403, 404 |
| `/api/queries/{id}` | DELETE | Admin | 204 | 401, 403, 404 |

**Authentication.** Login returns a 15-minute JWT access token and a 7-day refresh token. Send the access token as `Authorization: Bearer <token>`.
Refresh tokens are stored only as SHA-256 hashes. Each refresh revokes the old token and issues a new pair (rotation). Presenting an already-used refresh token revokes that whole token chain (reuse detection). Logout revokes the caller's refresh token.
A deactivated user is refused at login and refresh. An access token already issued stays valid until it expires (at most 15 minutes).

**Status codes used:** 200 OK, 201 Created (with a `Location` header), 204 No Content, 400 Bad Request (validation or a business rule), 401 Unauthorized (no valid token), 403 Forbidden (role not allowed), 404 Not Found (missing, or not yours).

## Testing the API with Postman

1. Start the API (`dotnet run --project Sqms.Api`).
2. Import `SQMS-API.postman_collection.json` and `SQMS-Local.postman_environment.json`, then select the **SQMS Local** environment (its `baseUrl` is `http://localhost:5253`).
3. Run the collection in order with the Collection Runner. The Auth folder logs in first and saves the tokens; later requests reuse them, and a script saves the id of the query it creates.
4. Each request has a success case and a failure case with `pm.test` assertions on the status code, response time and body.

Access tokens last 15 minutes. If you see unexpected 401 responses, run the Login requests again.
Swagger UI at `http://localhost:5253/swagger` is a second way to try the endpoints.

## Notes

- Delete rules: most foreign keys are `Restrict` (SQL Server rejects multiple cascade paths to the users table); only a query's responses are deleted with it.
- Internal notes are filtered out of the database query itself for students, so they never reach a ViewModel or DTO.
- There is no unit-test project. Verification was done with the Postman collection (API) and manual role walkthroughs (MVC).
- Do not commit `bin/`, `obj/`, `.vs/` or `secrets.json`.
