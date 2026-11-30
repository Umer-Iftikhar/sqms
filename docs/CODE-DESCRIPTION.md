# SQMS code description (Phases 1-2)

What has been built so far, where it lives, and why it was done this way.
Status: Phase 1 (Core) and Phase 2 (MVC auth) complete. Builds with 0 errors / 0 warnings.

## 1. Phase 1: Core

### Common types (`Sqms.Core/Common`)
| File | Purpose |
|---|---|
| `Roles.cs` | Role name constants `Admin`, `Staff`, `Student`, used everywhere so spelling never differs. |
| `SqmsClaimTypes.cs` | Custom claim name `departmentId`, shared by the cookie (Web) and the JWT (Api). |
| `CurrentUser.cs` | `record CurrentUser(UserId, Role, DepartmentId?)`: who is calling a service. Web builds it from cookie claims, Api from JWT claims, so services never depend on `HttpContext`. |
| `ServiceResult.cs` | Result of a service call: `Ok`, `NotFound`, `Forbidden`, `Invalid` + message (`ServiceResult<T>` also carries data). Web maps it to views/redirects, Api to status codes. |

### Models and database (`Sqms.Core/Models`, `Sqms.Core/Data`)
- `[MaxLength]` on all strings (Title 200, Description/Message 4000, names 100,
  RegistrationNo 30) so columns are not `nvarchar(max)`.
- Unique index on `Departments.Name` and `QueryCategories.Name` (no duplicates).
- Delete rules: Restrict on Query -> Student/AssignedStaff/Category/Department
  (SQL Server rejects multiple cascade paths to AspNetUsers); responses cascade
  with their Query.
- Migration `InitialCreate` in `Sqms.Core/Data/Migrations`, applied to `SqmsDB` (LocalDB).

### Seeder (`Sqms.Core/Data/DbSeeder.cs`)
Runs on every Web start and only adds what is missing (idempotent).
- 3 roles, 4 departments (Computer Science, Examinations, Accounts, Student Affairs),
  5 categories (Academic, Examination, Fee and Finance, Hostel, Other).
- 5 users. **Demo password for all: `Pass@123`** (demo only, documented for the examiner).

| Email | Role | Department |
|---|---|---|
| admin@sqms.local | Admin | - |
| cs.staff@sqms.local | Staff | Computer Science |
| exam.staff@sqms.local | Staff | Examinations |
| ali@sqms.local | Student | - |
| sara@sqms.local | Student | - |

- 4 sample queries (Submitted, Assigned, InProgress, Resolved) with replies,
  including one internal note, only seeded on an empty database.

### Services (`Sqms.Core/Services`)
**QueryService**: owns ALL query rules so Web and Api enforce the same thing.
- *Visibility*: Student sees own queries, Staff sees own department, Admin sees all.
  A query the caller may not see returns **NotFound, never Forbidden**, so ids cannot be probed.
- *Internal notes* are removed in the SQL itself (filtered `Include`) for students,
  not just hidden in the view.
- *Create / edit / delete*: only students create; edit and delete only while
  `Submitted`; admin may delete any query (API DELETE).
- *Replies*: owner student and department staff; not on a Closed query; only staff
  may post internal notes.
- *Status transitions*:
  - Staff: Assigned -> InProgress, InProgress -> Resolved.
  - Student: Resolved -> Closed; Resolved -> InProgress (reopen, **once only**, sets `WasReopened`).
  - Admin: any open query -> Closed, plus the staff transitions.
  - Submitted -> Assigned only through `AssignAsync` (a department is needed).
- *Assign / reassign* (admin): sets department, clears `AssignedStaffId`, status = Assigned.
- *Counts*: per status, per department, and "open" (Assigned + InProgress) for staff home.

**CatalogService**: departments and categories CRUD. Delete is blocked while
queries (or staff, for departments) still use it.

**AdminService**: user list (`UserSummary`, never exposes `PasswordHash`), create
user (also used by student registration), edit (role, department, active), activate/
deactivate. Admin cannot deactivate themselves. Staff must have a department.
Passwords are hashed by Identity's `UserManager`.

## 2. Phase 2: MVC authentication (`Sqms.Web`)
- `Program.cs`: DbContext, `AddIdentity` with cookie auth, cookie paths
  (`/Account/Login`, `/Account/Logout`, `/Account/AccessDenied`), services registered, seeder called.
- `Infrastructure/SqmsClaimsPrincipalFactory.cs`: adds `FullName` and staff
  `departmentId` claims to the login cookie, so building `CurrentUser` needs no DB call.
- `Infrastructure/ClaimsPrincipalExtensions.cs`: `User.ToCurrentUser()`.
- `Controllers/AccountController.cs`:
  - Register: **students only** (role fixed in code), signs in after success.
  - Login: same message "Invalid email or password." for unknown email and wrong
    password (emails cannot be probed); **inactive users are blocked**; only local
    `returnUrl` is followed (no open redirect).
  - Logout (POST + antiforgery), AccessDenied.
- ViewModels with data annotations (`ViewModels/Account`), validation messages shown in views.
- `_Layout.cshtml`: role-based menu (Student / Staff / Admin links), user name +
  role badge, logout button, TempData success/error alerts.
- Template Privacy page removed.

## 3. Design choices (for the viva)
1. **Someone else's query returns NotFound**, not Forbidden: a student cannot tell
   whether query id 7 exists.
2. **Internal notes are filtered in SQL**, so they never even reach a student's view model.
3. **Same login error for unknown email and wrong password**, so emails cannot be guessed.
4. **Security stamp + 1-minute validation interval**: when the admin deactivates a
   user or changes their role/department, the stamp is updated and the old cookie
   stops working within a minute.
5. **Assumption**: the staff member who moves a query to InProgress becomes its
   handler (`AssignedStaffId`).

## 4. Tests run (curl against the running app)
| Check | Result |
|---|---|
| Admin login with correct password | 302 to home, admin menu shown |
| Wrong password / unknown email | Same "Invalid email or password." |
| Empty login form | "Email is required." / "Password is required." |
| POST without antiforgery token | 400 |
| Deactivated user logs in | Blocked with "Your account has been deactivated." |
| Register new student | 302 to home, student menu shown |
| Register with existing email | "Username ... is already taken." |
| Password mismatch | "Passwords do not match." |
| Staff login | Only "Department Queries" link shown |
| Logout | 302 to login, anonymous menu shown |
| Access denied page | 200 |

Test accounts created during testing were deleted afterwards.

## 5. Known notes
- Menu links for Queries / Staff / Admin pages return 404 until Phases 3-5.
- `dotnet-ef` tool is 9.0.17 (packages are EF Core 10). It works but warns;
  `dotnet tool update -g dotnet-ef` removes the warning.
