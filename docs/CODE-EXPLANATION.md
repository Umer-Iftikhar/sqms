# SQMS: code explanation

A walkthrough of the Student Query Management System codebase: what each file
does, how data moves through the system, and why each design decision was made
(with its effects, good and bad). Written for viva preparation.

> **Snapshot:** commit `b9fd4d5`, end of Phase 1 task 5 in `TASKS.md`.
> Built so far: enums, domain models, `ApplicationUser`, `ApplicationDbContext`.
> Not built yet: migrations, seeder, services, Identity/JWT wiring, real controllers.
> Sections marked **(planned)** describe the design in `ARCHITECTURE.md`, which is
> not code yet. Update this file as phases finish.

---

## 1. Big picture

```
            +-------------------+        +-------------------+
 Browser -->|  Sqms.Web (MVC)   |        |  Sqms.Api (REST)  |<-- Postman
 (cookie)   |  Controllers      |        |  Controllers      |   (JWT bearer)
            |  ViewModels/Views |        |  DTOs, TokenSvc   |
            +---------+---------+        +---------+---------+
                      |   both reference Core, never each other
                      v                            v
            +-----------------------------------------------+
            |                  Sqms.Core                     |
            |  Models, Enums, ApplicationDbContext,          |
            |  Migrations, Seeder, Services (QueryService)   |
            +-----------------------+-----------------------+
                                    | EF Core 10
                                    v
                        SQL Server LocalDB: SqmsDB
```

| Project | Type | Purpose | References |
|---|---|---|---|
| `Sqms.Core` | Class library | Domain model, database, business rules | EF Core SqlServer, Identity.EntityFrameworkCore |
| `Sqms.Web` | ASP.NET Core MVC | Assignment 3: cookie login, Razor views | Core, EF Core Design |
| `Sqms.Api` | ASP.NET Core Web API (controllers) | Assignment 4: JWT + refresh tokens | Core, JwtBearer, OpenApi |

**Decision: three projects, shared Core.**
- *Why:* both assignments use the same data and the same rules. Putting them in
  Core means they are written once.
- *Effect (+):* a fix to a rule (e.g. "reopen once") applies to MVC and API
  together. The two hosts differ only in authentication and in output shape
  (views or JSON).
- *Effect (+):* Web and Api never reference each other, so the API cannot use
  cookie auth or MVC views by accident.
- *Effect (−):* both hosts point at the same database, so only one of them
  should own migrations. Here that is Web (`--startup-project Sqms.Web`).

**Solution file.** `Sqms.slnx` is the newer XML solution format that this SDK's
`dotnet new sln` produces. `dotnet build` and `dotnet ef` find it automatically
(see `NOTES.md`).

---

## 2. Sqms.Core, file by file

### 2.1 `Sqms.Core.csproj`
- `net10.0`, `Nullable` enabled, `ImplicitUsings` enabled.
- Packages are pinned to **10.0.15**. The latest NuGet versions (11.x) target
  net11.0, and no .NET 11 SDK is installed (`NOTES.md`, "Package versions").
- *Effect of `Nullable`:* the compiler warns when a non-nullable reference
  could be null. This is why models use `= string.Empty` and `= null!` (2.4).

### 2.2 Enums: `Enums/QueryStatus.cs`, `Enums/QueryPriority.cs`

```csharp
public enum QueryStatus { Submitted = 0, Assigned = 1, InProgress = 2, Resolved = 3, Closed = 4 }
public enum QueryPriority { Low = 0, Medium = 1, High = 2 }
```

**Decision: enums with explicit integer values, stored as `int`.**
- *Why:* the lifecycle has five fixed values. An enum turns a typo into a
  compile error, which a string column would not.
- *Effect (+):* `int` columns are small and quick to filter
  (`WHERE Status = 2`).
- *Effect (−):* the numbers are what get stored. **Never reorder or renumber
  these values after data exists**, or old rows will change meaning. Writing the
  numbers explicitly makes that visible.
- *Effect (−):* the raw table shows `2`, not `InProgress`, so reports and SQL
  screenshots need the mapping.
- The API must still validate incoming values. `(QueryStatus)99` is a legal C#
  cast, so a PUT should check `Enum.IsDefined` (SPEC 4: "status must be one of
  the five values").

### 2.3 `Models/ApplicationUser.cs`

```csharp
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string RegistrationNo { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }          // Staff only
    public Department? Department { get; set; }
    public bool IsActive { get; set; } = true;      // blocked at login if false
}
```

- **Extends `IdentityUser`**, which already has `Id` (string GUID), `Email`,
  `UserName`, `PasswordHash`, `SecurityStamp`, lockout fields and more. We add
  only what SQMS needs.
- **`DepartmentId` is nullable.** Only Staff belong to a department; Students
  and Admins have `null`. *Effect:* one users table serves all roles with no
  separate Staff table. The cost is that nothing in the database forces a Staff
  user to have a department, so the admin service must enforce it.
- **`IsActive` defaults to `true`.** Deactivating keeps the user's history
  (their queries and replies) and blocks login. *Why not delete?* Restrict FKs
  (2.6) would block the delete anyway, and deleting would lose the audit trail.
  *Effect (planned):* the check has to run at MVC login, API login **and** API
  refresh. An already-issued JWT stays valid until it expires (~15 min). This
  is a known, documented limitation.
- **Role is not a column.** Roles live in Identity's `AspNetRoles` and
  `AspNetUserRoles` tables. *Effect:* `[Authorize(Roles = "Admin")]` works
  without extra code, and one user could hold several roles, though SQMS gives
  each user one.
- `RegistrationNo` is stored as an empty string (not null) for staff and admin.

### 2.4 `Models/Department.cs`, `Models/QueryCategory.cs`
Simple lookup entities with `Id` and `Name` (Department also has an optional
`Description`). Their navigation collections are created up front:

```csharp
public ICollection<Query> Queries { get; set; } = new List<Query>();
```

*Why `= new List<>()`:* code can `Add` to the collection, or count it, without
checking for null first.

**The `= null!` pattern** (e.g. `public QueryCategory Category { get; set; } = null!;`)
tells the compiler: "EF will fill this in when it is loaded, don't warn me." It
does **not** guarantee a value. If a query is loaded without `.Include(q => q.Category)`,
`Category` is still null at runtime. *Effect:* every service query that reads a
navigation must `Include` it, or project to a DTO/ViewModel with `Select`.

### 2.5 `Models/Query.cs`: the central entity

| Property | Type | Meaning / rule |
|---|---|---|
| `Id` | int | PK, identity |
| `Title`, `Description` | string | required by type (non-null) |
| `Status` | `QueryStatus` | defaults to `Submitted` |
| `Priority` | `QueryPriority` | defaults to `Low` (enum 0) unless the form sets it |
| `CreatedOn` | DateTime | `DateTime.UtcNow`, set in C# |
| `WasReopened` | bool | enforces "reopen once" (SPEC 2) |
| `StudentId` → `Student` | string FK | owner; required |
| `CategoryId` → `Category` | int FK | required |
| `DepartmentId` → `Department` | int? FK | **null until an admin assigns** |
| `AssignedStaffId` → `AssignedStaff` | string? FK | optional individual staff member |
| `Responses` | collection | the conversation |

Decisions in this class:
- **`WasReopened` flag instead of a reopen counter or a history table.**
  The rule is "once", so one bool is enough and easy to explain. *Effect:* the
  table records *that* the query was reopened but not *when*.
- **Nullable `DepartmentId`.** A student does not choose a department; the admin
  routes the query (`Submitted → Assigned`). *Effect:* staff visibility is
  `q.DepartmentId == currentUser.DepartmentId`, so unassigned queries are
  invisible to all staff, which is correct. Reassigning (SPEC 2 draft
  assumption) changes `DepartmentId`, clears `AssignedStaffId`, and sets status
  back to `Assigned`.
- **`CreatedOn = DateTime.UtcNow` in C#, not a SQL default.** *Effect:* the
  value is UTC, so views should convert it with `.ToLocalTime()` for display.
  Rows inserted with raw SQL do not get a default value.
- **Status is a plain property, not a state machine class.** Legal transitions
  are checked in `QueryService` (planned, 4.2). *Effect:* the entity is simple,
  but any code that sets `Status` directly skips the rules. That is why all
  query access must go through the service.

### 2.6 `Models/QueryResponse.cs`
One message in a query's conversation: `QueryId`, `ResponderId`, `Message`,
`IsInternalNote`, `CreatedOn`.

**Decision: internal notes are rows in the same table, marked with a flag.**
- *Why:* staff notes and public replies share the same shape and appear in one
  timeline for staff.
- *Effect (+):* one table, one query, and staff see everything in order.
- *Effect (−, security):* every read made for a student **must** filter
  `!r.IsInternalNote`. One missed filter leaks notes. The defence is to do this
  filtering in only one place, `QueryService`, and to give students DTOs and
  ViewModels that are built after filtering.

### 2.7 `Data/ApplicationDbContext.cs`

```csharp
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
```

- **`IdentityDbContext<ApplicationUser>`** adds every Identity table
  (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, claims, logins, tokens) to
  the same database as the domain tables. *Effect:* one database and one
  migration history, so a `Query.StudentId` can be a real FK to `AspNetUsers.Id`.
- **`base.OnModelCreating(modelBuilder)` is called first.** Without it the
  Identity tables have no keys configured and the migration fails.
- **DbSets use `=> Set<T>()`** instead of `{ get; set; }`. This works the same
  way and avoids nullable warnings on uninitialised properties.

#### Delete rules: the most likely viva question

| Relationship | Behaviour | Why |
|---|---|---|
| Query → Student | **Restrict** | cascade-path conflict (below); keeps history |
| Query → AssignedStaff | **Restrict** | same |
| Query → Category | **Restrict** | SPEC: block delete if in use |
| Query → Department | **Restrict** | SPEC: block delete if in use |
| QueryResponse → Query | **Cascade** | a conversation has no meaning without its query |
| QueryResponse → Responder | **Restrict** | third path to AspNetUsers (below) |
| ApplicationUser → Department | **Restrict** | do not silently remove staff from a department |

**The multiple cascade paths problem.** SQL Server refuses to create a schema
where deleting one row could reach the same table along more than one cascade
path. `AspNetUsers` can be reached from `Queries` (via `StudentId` and
`AssignedStaffId`), and `QueryResponses` reaches both `Queries` and `AspNetUsers`.
If several of these cascaded, `dotnet ef database update` would fail with
*"may cause cycles or multiple cascade paths"*. The fix is to make every user,
department and category FK `Restrict`, and keep cascade only on
Query → Responses.

**Effects to know:**
- Deleting a user, department or category that is still referenced throws a
  `DbUpdateException` (FK violation). The planned Catalog/Admin services must
  check first (`AnyAsync(q => q.CategoryId == id)`) and return a friendly
  "in use" message instead of letting the exception surface. The database
  rule is the backstop and the service check is the user experience.
- Deleting a `Query` (Admin `DELETE /api/queries/{id}`) also deletes its
  responses, in the same statement, done by the database.
- For the optional `ApplicationUser.DepartmentId`, EF's default would be
  *ClientSetNull*. Restrict was chosen instead, so a department with staff
  cannot be deleted (see `NOTES.md`).

#### Things the model does **not** configure yet (observations)
- **No string length limits.** `Title`, `Name`, `FullName` and the others become
  `nvarchar(max)`. They work, but they cannot be indexed and are not validated
  in the database. Consider `HasMaxLength` (or `[MaxLength]`) before the first
  migration so the schema matches the ViewModel `[StringLength]` rules.
- **No unique index** on `Department.Name` / `QueryCategory.Name`, so
  duplicates are possible unless the service checks.
- No indexes beyond the PKs and the FK indexes EF adds automatically. Those FK
  indexes already cover filtering by student and by department; `Status` has
  no index, which is fine at this data size.

These are suggestions; nothing was changed in code.

### 2.8 Entity-relationship diagram

```mermaid
erDiagram
    AspNetUsers ||--o{ Queries : "submits (StudentId)"
    AspNetUsers |o--o{ Queries : "assigned (AssignedStaffId?)"
    AspNetUsers ||--o{ QueryResponses : "writes (ResponderId)"
    Departments |o--o{ AspNetUsers : "staff (DepartmentId?)"
    Departments |o--o{ Queries : "routed to (DepartmentId?)"
    QueryCategories ||--o{ Queries : "classifies"
    Queries ||--o{ QueryResponses : "conversation (cascade)"
    AspNetUsers ||--o{ AspNetUserRoles : ""
    AspNetRoles ||--o{ AspNetUserRoles : ""
    AspNetUsers ||--o{ RefreshTokens : "planned A4"
```

---

## 3. Sqms.Web and Sqms.Api: current state

Both are still close to the `dotnet new` templates.

**Sqms.Web**
- `Program.cs` registers only `AddControllersWithViews()`. The pipeline is
  exception handler/HSTS (outside Development) → HTTPS redirect → routing →
  authorization → static assets → default route `{controller=Home}/{action=Index}/{id?}`.
- Not wired yet: `AddDbContext`, `AddIdentity`, cookie paths,
  `UseAuthentication()` (Phase 2). **Order matters later:** `UseAuthentication()`
  must come before `UseAuthorization()`.
- `HomeController` and the Home/Error views come from the template.
- References `Microsoft.EntityFrameworkCore.Design` because it is the
  **startup project for migrations**. The `dotnet ef` tool needs Design in the
  startup project, and it needs the DbContext registration, which is added in
  Phase 2 (until then `migrations add` cannot build a context).
- Has a `UserSecretsId`, so the real connection string can be kept out of git.

**Sqms.Api**
- `Program.cs`: `AddControllers()`, `AddOpenApi()` (mapped in Development only),
  HTTPS redirect, authorization, `MapControllers()`.
- `WeatherForecastController` / `WeatherForecast.cs` are template leftovers to
  delete in Phase 7/8.
- `appsettings.json` has a `Jwt` section with **sample** values:
  Issuer `SqmsApi`, Audience `SqmsClient`, a placeholder Key, 15-minute access
  tokens, 7-day refresh tokens. The real key goes in user-secrets
  (`UserSecretsId` is set).

**Configuration (both):** `ConnectionStrings:DefaultConnection` →
`(localdb)\mssqllocaldb`, database `SqmsDB`, Windows auth (`Trusted_Connection`),
`MultipleActiveResultSets=true` (allows several open readers on one
connection, which helps if lazy-style access ever happens during a loop).

---

## 4. Data flow

### 4.1 Request flow, both hosts (planned)

```mermaid
sequenceDiagram
    participant C as Browser / Postman
    participant H as Web or Api controller
    participant S as QueryService (Core)
    participant D as ApplicationDbContext
    participant DB as SqmsDB

    C->>H: HTTP request (cookie or Bearer JWT)
    H->>H: [Authorize(Roles)] + ModelState check
    H->>H: build CurrentUser(UserId, Role, DepartmentId) from claims
    H->>S: e.g. GetByIdAsync(id, currentUser)
    S->>D: LINQ with role filter (+ AsNoTracking for reads)
    D->>DB: SQL
    DB-->>D: rows
    D-->>S: entities
    S-->>H: ServiceResult (Ok / NotFound / Forbidden / Invalid)
    H-->>C: View/Redirect (Web) or 200/201/204/400/404 JSON (Api)
```

Key points:
1. **Controllers know nothing about rules.** They translate HTTP into a
   service call and translate the result back into HTTP.
2. **`CurrentUser` is the only link between auth and the rules.** Web fills it
   from cookie claims and Api from JWT claims. The service does not care which,
   so the same rules apply in both apps.
3. **`ServiceResult` keeps services free of HTTP.** Core has no
   `IActionResult`. Each host maps the result: Web goes to views and TempData,
   Api goes to status codes.
4. **Entities never leave the host.** ViewModels (Web) and DTOs (Api) are
   built from entities, so `PasswordHash`, `SecurityStamp` and internal notes
   cannot be serialised by accident.

### 4.2 Visibility rules applied in QueryService (planned)

| Role | Sees | Someone else's query |
|---|---|---|
| Student | `q.StudentId == user.UserId` | **404 NotFound** |
| Staff | `q.DepartmentId == user.DepartmentId` | **404 NotFound** |
| Admin | all | n/a |

**Decision: NotFound, never Forbid, for queries the user cannot see.**
*Effect:* an attacker cannot tell "exists but not yours" from "doesn't exist",
so ids cannot be probed. The cost is that legitimate debugging is slightly
harder because both cases look the same.

### 4.3 Query lifecycle (status data flow)

```mermaid
stateDiagram-v2
    [*] --> Submitted : Student creates
    Submitted --> Assigned : Admin assigns department
    Assigned --> Assigned : Admin reassigns (clears AssignedStaffId)
    Assigned --> InProgress : Staff
    InProgress --> Resolved : Staff
    Resolved --> Closed : Student (or Admin)
    Resolved --> InProgress : Student reopen, only if !WasReopened
    Closed --> [*]
    note right of Submitted : Student may edit/delete only here
```

- Admin can close any query from any state.
- Staff can never set `Submitted` or `Closed`.
- Follow-up replies are allowed in every state except `Closed`.
- The reopen sets `WasReopened = true` in the same `SaveChangesAsync` as the
  status change, so the two values cannot get out of step.

### 4.4 Example: student creates a query (planned MVC flow)
1. `GET /Queries/Create` → the controller loads categories (`AsNoTracking`)
   into a `CreateQueryViewModel` → the view renders a form with an antiforgery token.
2. `POST /Queries/Create` → `[ValidateAntiForgeryToken]` → `ModelState.IsValid`?
   If not, show the form again with messages.
3. The controller builds `CurrentUser` and calls `QueryService.CreateAsync(vm data, user)`.
4. The service creates a `Query` with `StudentId = user.UserId`,
   `Status = Submitted`, `DepartmentId = null`, `CreatedOn = UtcNow`, then
   `Add` + `SaveChangesAsync`.
5. `ServiceResult.Ok(id)` → the controller redirects to `Details/{id}` (the
   Post/Redirect/Get pattern stops a page refresh from submitting twice).

The `StudentId` comes from the claims, **never from the form**. A student
cannot create a query on someone else's behalf by editing hidden fields.

### 4.5 Example: API authentication and refresh rotation (planned)

```mermaid
sequenceDiagram
    participant P as Postman
    participant A as AuthController
    participant U as UserManager
    participant T as TokenService
    participant DB as RefreshTokens

    P->>A: POST /api/auth/login {email, password}
    A->>U: FindByEmail + CheckPasswordAsync, IsActive?
    A->>T: create access JWT (sub, email, role, departmentId; 15 min)
    A->>DB: store SHA-256(refresh) (7 days)
    A-->>P: 200 {accessToken, refreshToken}
    P->>A: POST /api/auth/refresh {refreshToken}
    A->>DB: find by hash; revoked? -> revoke whole chain, 401
    A->>DB: revoke old, ReplacedByTokenHash = new hash, insert new
    A-->>P: 200 {new accessToken, new refreshToken}
```

- **Only the hash is stored.** If the database leaks, the stored values cannot
  be used as tokens.
- **Rotation with reuse detection.** A stolen refresh token works at most once.
  When the real client later sends the same (now revoked) token, the reuse is
  detected and every token in the chain is revoked, which logs out the
  attacker too.
- **JWT is the default scheme in the API, with no cookies.** API failures
  return 401/403 status codes, not a 302 redirect to a login page, so Postman
  tests can check the status codes.

---

## 5. Design decisions and their effects: summary

| # | Decision | Benefit | Cost / risk |
|---|---|---|---|
| 1 | Core shared by Web and Api | rules written once, same accounts in both apps | one DB and migration owner must be coordinated |
| 2 | Business rules only in `QueryService` | thin controllers, one place to defend in the viva | a controller that uses `DbContext` directly skips the rules |
| 3 | `CurrentUser` built from claims | service does not depend on the auth type | the claims must include `DepartmentId` for staff |
| 4 | `ServiceResult` instead of exceptions or `IActionResult` | Core stays free of HTTP; outcomes are explicit | a small amount of mapping code in each host |
| 5 | NotFound for others' queries | ids cannot be probed | 403 and 404 cannot be told apart from outside |
| 6 | Enums stored as int | type safety, compact columns | never renumber; raw SQL shows numbers |
| 7 | `WasReopened` bool | simple "once" rule | no timestamp of the reopen |
| 8 | Nullable `Query.DepartmentId` | admin routes queries | unassigned queries need an admin view |
| 9 | Internal notes as a flag | one timeline for staff | every student read must filter |
| 10 | Restrict deletes, cascade only Query → Responses | valid SQL Server schema; history kept | deletes must be checked first or they throw |
| 11 | Deactivate (`IsActive`) instead of delete | audit trail kept | must check at login and refresh; live JWT valid up to 15 min |
| 12 | Identity tables in the same DbContext | real FKs to users; one migration | Core depends on the Identity EF package |
| 13 | ViewModels/DTOs, never entities | no PasswordHash or notes leak; no over-posting | mapping code |
| 14 | `AsNoTracking()` on reads | faster, no accidental saves | must load tracked entities when updating |
| 15 | Refresh tokens hashed and rotated | stolen token use is limited | extra table and code |
| 16 | Secrets in user-secrets, samples in appsettings | nothing secret in git | each machine must set its secrets |
| 17 | Pinned 10.0.15 packages on net10.0 | matches the installed SDK | must upgrade together if .NET 11 is required |

---

## 6. Current gaps and risks (as of `b9fd4d5`)

- **No migration yet.** The schema exists only in C#. Add string lengths before
  the first migration if you want them; adding them afterwards needs another
  migration.
- **Web `Program.cs` does not register the DbContext.** `dotnet ef migrations add`
  will fail until Phase 2 wiring, or a design-time factory, exists.
- **The Api template still has the WeatherForecast** controller and model.
- **No enforcement that Staff have a DepartmentId.** This has to be a service
  rule.
- **No automated tests** (by design: Postman + manual role walkthrough, see
  `NOTES.md`).

---

## 7. Likely viva questions (short answers)

- *Why does Restrict appear everywhere?* SQL Server rejects multiple cascade
  paths to `AspNetUsers`, and the SPEC wants deletes blocked while a record is
  in use.
- *Why does a Staff user get 404, not 403, on another department's query?* So
  ids cannot be probed.
- *Where is "reopen once" enforced?* In `QueryService`, using `Query.WasReopened`.
  The entity stores the fact and the service applies the rule.
- *How do students never see internal notes?* The service filters
  `IsInternalNote` for the Student role before mapping to a ViewModel or DTO.
- *Why `null!` on navigations?* It silences the nullable warning; EF fills the
  property when the query uses `Include`.
- *Why store only a hash of the refresh token?* A leaked database does not
  give an attacker usable tokens.
- *What happens if a deactivated user still holds a JWT?* It works until it
  expires (≤15 min). Login and refresh are blocked.
- *Why are Web and Api separate projects?* Separate auth models (cookie vs
  JWT), with the same Core underneath.
