# SQMS code description (Phases 1-3)

What has been built so far, where it lives, and why it was done this way.
Status: Phase 1 (Core), Phase 2 (MVC auth) and Phase 3 (MVC student) complete.
Builds with 0 errors / 0 warnings. Phases 4-10 not started (no Admin/Staff
controllers, Api still has the template WeatherForecast controller).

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
  Since Phase 6 it can be overridden with `Seed:DemoPassword` (user-secrets); see 2k.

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

## 2b. Phase 3: MVC student (`Sqms.Web`)

### Files
| File | Purpose |
|---|---|
| `Controllers/QueriesController.cs` | Student area. `[Authorize(Roles = Student)]` on the class, so staff/admin get Access Denied and anonymous users go to Login. |
| `ViewModels/Queries/QueryCreateViewModel.cs` | Create form: Title (200), CategoryId (nullable so "-- select --" fails `[Required]`), Description (4000), Priority. `Categories` dropdown is `[ValidateNever]`. |
| `ViewModels/Queries/QueryEditViewModel.cs` | Inherits the create model and adds `Id`, so the validation rules exist in one place. |
| `ViewModels/Queries/QueryListItemViewModel.cs` | One row of "My Queries": title, category, department (null = "Not assigned yet"), priority, status, date. |
| `ViewModels/Queries/QueryDetailsViewModel.cs` | Query + conversation + reply form. `CanReply/CanClose/CanReopen/CanEditOrDelete` only decide which buttons are **shown**. |
| `ViewModels/Queries/ReplyViewModel.cs` | Follow-up message (required, max 4000). |
| `Views/Queries/Index, Create, Edit, Details.cshtml` | Bootstrap pages. Details shows the conversation ("You" vs staff name), Edit/Delete only while Submitted, Close/Reopen only while Resolved. |
| `Views/Shared/_StatusBadge.cshtml` | One badge colour per status, reused by every list/details page (will be reused by Staff and Admin). |

### Actions
| Action | Verb | What it does | Failure handling |
|---|---|---|---|
| `Index` | GET | `QueryService.GetListAsync` (student sees own queries only), newest first | - |
| `Create` | GET/POST | Validates, then `CreateAsync`. Status, owner and date are set by the service, never taken from the form | Invalid -> form again with message |
| `Details` | GET | `GetDetailsAsync`; internal notes already removed in SQL | Not own / missing -> 404 |
| `Edit` | GET/POST | Only while Submitted; `UpdateAsync` re-checks owner + status | Not own -> 404; not Submitted -> redirect with error |
| `Delete` | POST only | `DeleteAsync`; browser `confirm()` is only a UX guard | Not own -> 404; not Submitted -> error |
| `Reply` | POST | `[Bind(Prefix = "Reply")]` because fields are named `Reply.Message`; `isInternalNote` hard-coded `false` | Empty -> details page with message; Closed -> error |
| `Close` | POST | Resolved -> Closed | Wrong state -> error |
| `Reopen` | POST | Resolved -> InProgress, once only (`WasReopened`) | Second reopen -> "already been reopened once" |

Every POST has `[ValidateAntiForgeryToken]` and checks `ModelState` where a form
model is posted. The id always comes from the URL, not a hidden field.

### Why it is built this way (viva)
- **The controller does not check ownership itself.** `QueryService` only finds
  queries the caller may see; anything else comes back as NotFound, and the
  controller returns 404. One rule, one place, also reused by the API.
- **Buttons hidden AND rules enforced on POST.** Hiding a button is only UX; a
  hand-crafted POST is still rejected by the service (tested below).
- **Delete is POST, not a GET link**, so a crawler or prefetch can never delete data.
- **Dropdown refilled after a failed POST**: select lists are not posted back.
- **Dates stored in UTC**, shown with `ToLocalTime()`.
- **`white-space: pre-wrap`** keeps the student's line breaks; Razor still HTML-encodes
  the text (no XSS).

### Tests run (HttpClient script against the running app, ali and sara)
| Check | Result |
|---|---|
| ali's list / sara's list | ali sees 1, 2, 5; sara sees 3, 4 (own only) |
| Empty create form | 200, "Title is required.", "Please select a category." |
| ali creates a query | 302 to Details of the new id |
| sara GET Details / Edit of ali's query | 404 / 404 |
| sara POST Edit / Reply / Close / Reopen / Delete on ali's query | 404 on all five |
| Non-existent id | 404 (same answer as someone else's: ids cannot be probed) |
| Staff opens `/Queries` | 302 to Access Denied |
| Anonymous opens `/Queries` | 302 to Login |
| ali edits own Submitted query | Saved, new title shown |
| Empty reply | "Message is required." shown under the box |
| Reply | Appears in conversation |
| Close while Submitted (forged POST) | Rejected: "You can only close or reopen a Resolved query." |
| POST Delete without antiforgery token | 400 |
| ali deletes own Submitted query | 302 to list, Details then 404 |
| Edit / Delete on a Resolved query | Redirected back with error |
| Reopen Resolved query | Status InProgress, `WasReopened = 1` |
| Resolved again, reopen again (forged POST) | Rejected: "already been reopened once"; button replaced by "(already reopened once)" |
| Close Resolved query | Status Closed |
| Reply on Closed query (forged POST) | Rejected: "not allowed on a Closed query" |
| Internal note on query 3 | 3 responses in DB, sara sees 2 (note filtered) |
| Title 201 / description 4001 / reply 4001 chars (create and edit) | Rejected with the "at most N characters" message |
| Title exactly 200 + description exactly 4000 | Accepted (limits are inclusive) |
| Whitespace-only title | "Title is required." |
| Forged `CategoryId=999` (create and edit) | Rejected by service: "The selected category does not exist."; query 1 unchanged |
| Forged `Priority=7` / `Priority=abc` | Rejected by MVC's enum model binder ("The value '7' is invalid.") before the service runs; the service's `Enum.IsDefined` check stays as a second layer (the API relies on it) |
| Newly registered student | Gets role Student, empty "My Queries", can create, view and reply on own query, logs out/in and still sees it |
| New student vs ali's query (GET / POST Delete), ali vs new student's query | 404 both ways |

Still to check: client-side validation and look of the pages in a real browser;
admin assigning while the student has the Edit form open (now possible, Phase 4).
Reopen after a real staff "resolve" was tested end to end in Phase 5 task 2 (section 2h).

Test queries and the registered test student were deleted, and seeded query 4 was reset to Resolved / not reopened
afterwards. (The "Smoke test" query id 5, Closed and reopened, is left over from an
earlier session.)

## 2c. Phase 4 task 1: user management (`Sqms.Web`)

### Files
| File | Purpose |
|---|---|
| `Controllers/AdminController.cs` | `[Authorize(Roles = Admin)]`. `Users`, `CreateUser`, `EditUser`, `SetActive` (POST). `Index` redirects to Users until the dashboard (task 4). |
| `ViewModels/Admin/UserFormViewModel.cs` | Shared fields. `IValidatableObject`: reg no. required for **students**, department required for **staff**; message appears under the field. |
| `ViewModels/Admin/UserCreateViewModel.cs` / `UserEditViewModel.cs` | Create adds password + confirm; Edit adds `Id`, `IsActive`, `IsSelf`. |
| `ViewModels/Admin/UserListItemViewModel.cs` | Table row; no password data. |
| `Views/Admin/Users, CreateUser, EditUser.cshtml`, `_UserFormFields.cshtml` | Users table with Edit and Activate/Deactivate (POST forms); create/edit share one partial. |

### Why it is built this way (viva)
- **Rules stay in `AdminService`** (valid role, staff need an existing department,
  department cleared for non-staff, admin cannot deactivate/demote self, password
  hashed by Identity). The view model only repeats the role-dependent checks so the
  message shows next to the field.
- **Own account locked in the form**: role select and Active checkbox are disabled
  and a hidden field posts the value (disabled inputs are not posted). A forged POST
  is still refused by the service.
- **Security stamp**: editing or deactivating a user updates their stamp, so their
  old cookie stops working within 1 minute (tested). When the admin edits **their
  own** account, `RefreshSignInAsync` re-issues their cookie so they are not logged out.
- **Activate/Deactivate is POST** with antiforgery, never a GET link.
- **Fix in `AdminService`**: `GetUsersAsync`/`GetUserAsync` crashed (500) because EF
  cannot translate `OrderBy`/`Where` on a record built through its constructor. Now
  the id filter runs on the entity before the projection, and sorting is done in memory.
- **Known effect**: moving a staff member to another department leaves them as
  `AssignedStaff` on old queries they can no longer see; the new department's staff
  take over when they start work (they become the handler).

### Tests run (HttpClient script, admin / ali / cs.staff)
| Check | Result |
|---|---|
| Student / staff open `/Admin/Users` | 302 Access Denied; anonymous -> Login |
| Admin users list | 200, all 5 users, no password hash in HTML, 4 Deactivate buttons (not on self) |
| Empty form / staff without dept / student without reg no / password mismatch | Field messages shown |
| Duplicate email (create and edit) | "... is already taken." |
| Forged role `SuperUser` / forged department 999 | Rejected by service |
| No antiforgery token | 400; student forging POST -> Access Denied |
| Create staff in Computer Science | Role Staff, dept set, password stored as Identity hash (`AQAAAA...`); can log in, staff menu shown |
| Create admin with a department chosen | Department stored as NULL |
| Move staff to Examinations | Saved |
| Bad user id (GET/POST Edit, SetActive) | 404 |
| Forged POST: demote self / deactivate self (edit and SetActive) | Refused with message |
| Deactivate staff | Login blocked: "Your account has been deactivated." |
| Staff's open session after 70 s | Signed out (security stamp) |
| Admin's session after editing own name | Still logged in |
| Re-activate | Login works again |

Test users were deleted and the admin's name restored afterwards.

## 2d. Phase 4 task 2: department and category CRUD (`Sqms.Web`)

### Files
| File | Purpose |
|---|---|
| `Sqms.Core/Services/CatalogService.cs` | Added `GetDepartmentUsageAsync` / `GetCategoryUsageAsync`: each row with its query (and staff) count, in one SQL query (counts become `COUNT` sub-queries). |
| `Controllers/AdminController.cs` | `Departments`, `CreateDepartment`, `EditDepartment`, `DeleteDepartment` (POST); same four for categories. |
| `ViewModels/Admin/DepartmentViewModels.cs`, `CategoryViewModels.cs` | Form model (Name required, max 100; department Description max 500) and list row with `CanDelete`. |
| `Views/Admin/Departments, Categories.cshtml` | Table with usage counts; Delete enabled only when unused, otherwise a disabled button with a tooltip. |
| `Views/Admin/DepartmentForm, CategoryForm.cshtml` | One view for Add and Edit (`Id = 0` means new). |

### Why it is built this way (viva)
- **Delete blocked in three layers**: the button is disabled (UX), `CatalogService`
  refuses with a clear message (queries / staff), and the `Restrict` foreign keys
  in the database would refuse it anyway.
- **Usage counts shown in the list**, so the admin sees *why* Delete is disabled.
- **Duplicate names refused** by the service (`Trim()` first; SQL Server's default
  collation is case-insensitive, so "accounts" = "Accounts"), backed by the unique index.
- **One form view for Add and Edit**: less duplicated markup; the id travels in the URL.
- **New categories appear immediately** in the student's Create dropdown (read from the DB each time).

### Tests run (HttpClient script, admin / ali / cs.staff)
| Check | Result |
|---|---|
| Student / staff open any department/category page | 302 Access Denied; forged student Delete POST -> Access Denied, nothing deleted |
| Lists | Correct counts; Delete enabled for unused (Accounts, Student Affairs; Hostel, Other), disabled for the rest |
| Empty / spaces-only / 101-char name, 501-char description | Field messages shown |
| Duplicate name `Accounts`, ` accounts `, `hostel`, rename to existing | "... with this name already exists." |
| Save without changing the name | Allowed (not a duplicate of itself) |
| No antiforgery token | 400 |
| Create `  Library  ` | Stored trimmed; empty description stored as NULL |
| Bad id (GET/POST Edit, Delete) | 404 |
| Delete department with staff only / with queries only / with both | Refused with the matching message; department kept |
| Delete category used by queries | Refused: "This category is used by queries and cannot be deleted." |
| Delete unused department / category | Deleted, success message |
| New category | Shows in the student's New Query dropdown |

Temporary departments, categories and users were removed and query 5 restored afterwards.

## 2e. Phase 4 task 3: all queries, assign/reassign (`Sqms.Web`)

### Files
| File | Purpose |
|---|---|
| `Controllers/AdminController.cs` | `Queries` (GET, filters), `QueryDetails`, `Assign` (POST), `CloseQuery` (POST). Now also takes `QueryService`. |
| `ViewModels/Admin/AdminQueryViewModels.cs` | List page (filters + rows), details page (incl. internal notes), `AssignViewModel` (department required). |
| `ViewModels/Queries/QueryDetailsViewModel.cs` | `ResponseViewModel` gained `IsInternalNote` (always false for students; labels notes for admin/staff). |
| `Views/Admin/Queries.cshtml` | Filter by status, priority, department; columns incl. student and "Handled by"; unassigned rows get an "Assign" button. |
| `Views/Admin/QueryDetails.cshtml` | Query, full conversation with internal notes marked, assign/reassign form, Close button. |

### Why it is built this way (viva)
- **Filters are a GET form** (`/Admin/Queries?Status=0&DepartmentId=1`): nothing is
  changed, so no antiforgery token is needed, and the filtered list can be bookmarked
  or refreshed. Invalid values (`Status=abc`) are ignored by model binding, so the full list shows.
- **All rules in `QueryService`**: `AssignAsync` (admin only, department must exist,
  not Closed, not the same department) and `ChangeStatusAsync` (admin may close any open query).
- **Reassign rule (SPEC 2 draft)**: department changes, staff handler is cleared,
  status goes back to Assigned. The page warns and asks for confirmation first.
- **Assign makes the query read-only for the student** (edit/delete only while Submitted).
- **Admin sees internal notes**, labelled; the student still never receives them.
- Admin does not reply in the conversation (SPEC: replies are by the student and department staff).

### Tests run (HttpClient script, admin / ali / sara / cs.staff)
| Check | Result |
|---|---|
| Student / staff open the list or details, or POST Assign/Close | 302 Access Denied; data unchanged |
| List and each filter (status, priority, department, combined) | Row counts match the database |
| Invalid filter values `Status=abc&Priority=99` | 200, filters ignored, all rows |
| Filter selection kept after submit | Yes |
| Details of id 9999 / Assign 9999 / Close 9999 | 404 |
| Internal note on query 3 | Shown to admin with "Internal note" label; still absent from sara's page |
| Assign without department / department 999 | "Please select a department." / "The selected department does not exist." |
| Assign without antiforgery token | 400 |
| Assign Submitted query 1 to Computer Science | Status Assigned, department set, no handler; ali sees the department and can no longer edit |
| Assign to the same department again | "The query is already assigned to this department." |
| Reassign InProgress query 3 (with handler) to another department | Status Assigned, new department, handler cleared |
| Close query 2 | Status Closed; page hides Close and Assign; student sees "no more replies" |
| Close again / assign Closed query (forged POST) | "The query is already Closed." / "A Closed query cannot be reassigned." |

All query rows were restored to their exact previous state afterwards.

## 2f. Phase 4 task 4: admin dashboard (`Sqms.Web`)

### Files
| File | Purpose |
|---|---|
| `Sqms.Core/Services/QueryService.cs` | `DepartmentCount` now `(DepartmentId?, DepartmentName, Total, Open)`; `GetDepartmentCountsAsync` also counts open (Assigned + InProgress) per department. |
| `Controllers/AdminController.cs` | `Index` is now the dashboard (was a temporary redirect to Users). |
| `ViewModels/Admin/DashboardViewModel.cs` | Status counts (all five, lifecycle order), department rows, total, "awaiting assignment". |
| `Views/Admin/Index.cshtml` | Alert with "Assign now" when queries are Submitted; one card per status; per-department table (open / total). |

### Why it is built this way (viva)
- **Counted in SQL** (`GROUP BY Status`, `COUNT` sub-queries per department), not by
  loading all queries into memory.
- **Every status shown, even with 0**: `GetStatusCountsAsync` fills missing statuses with 0.
- **Cards and department rows link to the filtered All Queries list**, so the dashboard
  is also navigation.
- **"Unassigned" row has no link**: it is Submitted queries *plus* any the admin closed
  before assigning (seed query 5), so no single filter matches it. Found by the test below.

### Tests run
| Check | Result |
|---|---|
| Student / staff / anonymous open `/Admin` | Access Denied / Login |
| Status cards and department table (seed data) | Match the database exactly |
| Every card / department link | Filtered list shows the same number of rows |
| After assigning query 1 and closing query 4 | Cards, department rows and the alert update correctly |

Query rows were restored to their exact previous state afterwards.

## 2g. Phase 5 task 1: staff department list (`Sqms.Web`)

### Files
| File | Purpose |
|---|---|
| `Controllers/StaffController.cs` | `[Authorize(Roles = Staff)]`. `Index` (department list, status/priority filters), `Details` (read-only for now; reply, status and notes come in task 2). |
| `ViewModels/Staff/StaffQueryViewModels.cs` | List page (department name, filters, rows) and details (incl. internal notes). |
| `Views/Staff/Index.cshtml` | Department badge, GET filter form, table with student, category, handler, priority (High in red), status. |
| `Views/Staff/Details.cshtml` | Query + conversation with internal notes labelled. |

### Why it is built this way (viva)
- **Department check lives in `QueryService`** (`VisibleTo`): staff only get queries whose
  `DepartmentId` equals their `departmentId` claim. Another department's query, an
  unassigned one or a missing id all return **404** (ids cannot be probed).
- **The department comes from the login cookie claim**, not from the URL or a form, so a
  staff member cannot ask for another department. When the admin moves them, the security
  stamp signs them out and the new claim is issued at next login.
- **A staff member with no department sees nothing** and gets a clear message.
- **Admin is not given staff pages** (`Roles = Staff` only); admin has their own All Queries page.

### Tests run (cs.staff = Computer Science, exam.staff = Examinations)
| Check | Result |
|---|---|
| Student / admin open `/Staff`; anonymous | Access Denied / Login |
| cs.staff list / exam.staff list | Exactly the ids of their department in the database (2,4 / 3) |
| Filters (status, priority, combined); empty result; invalid values | Match database; "No queries match"; invalid ignored |
| exam.staff opens query 3 (own dept) | 200, internal note shown and labelled |
| cs.staff opens query 3 (other dept), query 1 (unassigned), 9999 | 404 |
| Staff uses the student route `/Queries/Details/2` | Access Denied |
| Admin reassigns query 3 to Computer Science | Moves from exam.staff's list (now 404) to cs.staff's list (200) |
| Staff member with no department | Warning message, no rows, details 404 |

Query rows restored and the temporary staff user deleted afterwards.

## 2h. Phase 5 task 2: reply, status change, internal notes (`Sqms.Web`)

### Files
| File | Purpose |
|---|---|
| `Controllers/StaffController.cs` | `Reply` (POST, `[Bind(Prefix = "Reply")]`), `ChangeStatus` (POST, target status from the button); details mapping moved to a helper reused when a reply fails validation. |
| `ViewModels/Staff/StaffQueryViewModels.cs` | `StaffReplyViewModel` (Message required, max 4000; `IsInternalNote` checkbox); `CanReply`, `CanStart`, `CanResolve`. |
| `Views/Staff/Details.cshtml` | "Start working" (Assigned) / "Mark as resolved" (InProgress) buttons, "waiting for the student" when Resolved, reply form with internal-note checkbox, closed message. |

### Why it is built this way (viva)
- **Only the next legal step is shown**, but `QueryService.ChangeStatusAsync` decides:
  staff may only do Assigned -> InProgress and InProgress -> Resolved. Close and reopen
  belong to the student (and admin may close).
- **One `ChangeStatus` action for both buttons**: the button posts the target status.
  A value that is not a status (`99`, `abc`) fails model binding; the controller checks
  `ModelState` so it is not silently treated as `Submitted`.
- **Starting work makes this staff member the handler** (`AssignedStaffId`).
- **Internal notes are a flag on the same reply** (`IsInternalNote`). Only staff may set
  it (service check), and `GetDetailsAsync` filters notes out **in SQL** for students.
- **Other department's staff get 404** on Reply/ChangeStatus too, not just on Details.

### Tests run (full lifecycle on query 2: ali / cs.staff / exam.staff / admin)
| Check | Result |
|---|---|
| Student / admin POST to staff actions | Access Denied |
| exam.staff Reply / ChangeStatus on a CS query; id 9999 | 404, nothing saved |
| No antiforgery token | 400 |
| Forged target while Assigned: Resolved, Closed, Submitted | "Staff can only move Assigned -> InProgress or InProgress -> Resolved ..." |
| Forged `Assigned` / `99` / `abc` | "already Assigned" / "Status must be ..." (twice) |
| Buttons per status | Assigned: Start only; InProgress: Resolve only; Resolved: neither, "waiting" text; Closed: no buttons, no reply form |
| Start working | InProgress, handler = cs.staff; starting again -> "already InProgress" |
| Empty / 4001-char reply | Field messages |
| Public reply / internal note | Saved with the right flag; ali sees the reply but **not** the note; staff and admin see the note labelled |
| Resolve | Resolved; staff cannot do Resolved -> InProgress (that is the student's reopen) |
| Student reopens, staff resolves again, student closes | 2 + reopened, then 3, then 4; reopen button hidden the second time |
| Forged reply / status change on Closed | "Replies are not allowed on a Closed query." / "A Closed query cannot change status." |

Query rows and responses restored to their exact previous state afterwards.

## 2i. Phase 5 task 3: open-query count on staff home (`Sqms.Web`)

### Files
| File | Purpose |
|---|---|
| `Controllers/HomeController.cs` | Now takes `QueryService` + `CatalogService`. For staff: open count (`GetOpenCountAsync`), Assigned / InProgress counts (`GetStatusCountsAsync`), department name. |
| `ViewModels/HomeViewModel.cs` | `StaffSummary` (null for students, admins and anonymous users). |
| `Views/Home/Index.cshtml` | Staff: "Open queries" total, plus Assigned ("new, not started") and In progress cards linking to `/Staff?status=...`; "All caught up" when 0; warning if no department. |

### Why it is built this way (viva)
- **Same department rule as the lists**: the counts go through `QueryService.VisibleTo`,
  so staff only ever count their own department. Computed in SQL (`COUNT` / `GROUP BY`).
- **Open = Assigned + InProgress**: work that still needs staff. Resolved waits for the
  student, Closed is finished.
- **The total card is not a link**: no single status filter matches two statuses (a link
  to the whole list would show Resolved/Closed too, so the numbers would not match).
  The Assigned and In progress cards do link to exactly matching lists.
- Home stays public (no `[Authorize]` on `HomeController`); counts are only computed for staff.

### Tests run
| Check | Result |
|---|---|
| Anonymous / student / admin home | No counts (login buttons / welcome) |
| cs.staff and exam.staff counts (seed) | Match the database for their own department |
| Assigned / In progress links | List shows the same number of rows |
| Staff starts a query, admin assigns one, staff resolves one, admin moves one between departments | Counts follow every change, in both departments; "All caught up" at 0 |
| Staff member with no department | Warning, no counts |

Query rows restored and the temporary staff user deleted afterwards.

## 2j. Phase 6 task 1: antiforgery + ModelState sweep (`Sqms.Web`)

### Audit (all 4 controllers, all views)
- **22 POST actions** (Account 3, Admin 11, Queries 6, Staff 2): every one has
  `[HttpPost]` + `[ValidateAntiForgeryToken]`.
- **22 POST forms** in the views: all built with tag helpers (`asp-action`), so the
  token is added automatically. The only 2 GET forms are the read-only filters
  (Admin All Queries, Staff list): nothing is changed, so no token is needed.
- **Every POST that receives a form model checks `ModelState.IsValid`** before calling a service.

### Fixed in this sweep
| Action | Problem | Fix |
|---|---|---|
| `Admin/SetActive(id, isActive)` | A missing or garbage `isActive` (`maybe`) silently bound as `false`, so a malformed request would **deactivate** the user. | `[BindRequired] bool isActive` + `ModelState` check -> 400. |
| `Queries/Delete`, `Close`, `Reopen`; `Admin/DeleteDepartment`, `DeleteCategory`, `CloseQuery` | No `ModelState` check; a non-numeric id (`/Delete/abc`) bound as 0 and only ended in 404 by luck. | `ModelState` check -> 400 (Close/Reopen in their shared helper). |
| `Account/Logout` | Takes no input. | Documented as exempt (comment); POST + antiforgery kept. |

### Tests run
| Check | Result |
|---|---|
| All 22 POST endpoints, right role, valid data, **no token** | 400 on all 22; no data changed (users, departments, categories, queries identical); Logout without token did not log out |
| GET on POST-only endpoints (Delete, Close, SetActive, DeleteCategory, CloseQuery, ChangeStatus, Logout) | 404, nothing done |
| Non-numeric id on the 6 id-only actions | 400 |
| SetActive with `isActive` missing / `maybe` | 400, user still active; valid `false` / `true` still work |
| Numeric id that is not yours (`Delete/999`) | Still 404 (ownership rule unchanged) |
| Token copied from sara's page, posted with ali's cookie | 400 (tokens are tied to the logged-in user) |
| Every POST form on 17 rendered pages (all roles) | Each form contains a token |

## 2k. Phase 6 task 2: secrets check

### What was checked
| Check | Result |
|---|---|
| Tracked config (`appsettings*.json` in Web and Api, `launchSettings.json`, `Sqms.Api.http`, `.claude/settings.json`) | No secrets. Connection string uses Windows auth (`Trusted_Connection`, no password). Api `Jwt:Key` is an obvious sample value. |
| Whole git history (23 commits), lines ever added matching password / pwd / user id / key / secret / bearer / private key | Only the sample JWT key, the documented demo password and Bootstrap code. No real secret ever committed. |
| Files ever committed: `bin/`, `obj/`, `.vs/`, `secrets.json`, `.env`, `.pfx`, `.pem`, `.key` | None. |
| EF migrations | No password hashes or users baked in (users are seeded at runtime). |
| `EnableSensitiveDataLogging` (would log SQL parameter values) | Not used. |
| User-secrets | Both projects had a `UserSecretsId`, but no `secrets.json` existed. |

### Changes
- **`.gitignore`**: added `secrets.json`, `*.user`, `.claude/settings.local.json` (the last was
  only ignored by the global git config, not by the repo).
- **Demo password read from configuration** (decision): `DbSeeder.SeedAsync(services, demoPassword)`;
  Web passes `Configuration["Seed:DemoPassword"]`. If not set, the documented default
  `Pass@123` is used so the examiner can still log in. Core does not read configuration
  itself: the host passes the value in (same idea as `CurrentUser`). Only used when a seed
  user is first created. Override with
  `dotnet user-secrets set "Seed:DemoPassword" "<password>" --project Sqms.Web`.
- **Real JWT key in Api user-secrets** (decision): a random 64-byte key (base64) was set
  with `dotnet user-secrets set "Jwt:Key" ... --project Sqms.Api`. It lives in
  `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json`, outside the repo; it overrides the
  sample value in Development. Phase 7 will make the Api refuse to start if `Jwt:Key` is
  still the sample value (e.g. on a machine without the user-secret).

### Tests run
| Check | Result |
|---|---|
| Fresh throwaway database `SqmsDB_SeedTest`, `Seed__DemoPassword=Other@456` | Seed users log in with `Other@456`; `Pass@123` rejected |
| Fresh throwaway database, setting not present | Seed users log in with `Pass@123`; `Other@456` rejected |
| Real `SqmsDB` | Untouched (5 users, 5 queries, 5 responses); test database dropped |
| Api `secrets.json` | Contains only `Jwt:Key`, 88 chars, not the sample, stored outside the repo |

## 2l. Phase 6: `[Range]` on id fields

The brief (section 8) lists `Range` among the data annotations. Added
`[Range(1, int.MaxValue)]` where an id comes from a dropdown: database ids start at 1,
so a forged `0` or negative value is rejected with a field message before any lookup
(the service still checks that the row exists).

| View model | Field | Message |
|---|---|---|
| `QueryCreateViewModel` (also Edit) | `CategoryId` | "Please select a valid category." |
| `AssignViewModel` | `DepartmentId` | "Please select a valid department." |
| `UserFormViewModel` (Add/Edit user) | `DepartmentId` (optional: `null` passes Range) | "Please select a valid department." |

Tests: `0` and `-5` rejected on create/edit query, assign and create staff (nothing saved);
`data-val-range` rendered for client-side validation on all three forms; valid category,
a student with no department, and the empty-category message still work.

## 2m. Phase 7 task 1: RefreshTokens entity + migration (`Sqms.Core`)

### Files
| File | Purpose |
|---|---|
| `Models/RefreshToken.cs` | `Id, UserId, TokenHash, CreatedOn, ExpiresOn, RevokedOn?, ReplacedByTokenHash?` (ARCHITECTURE 2) + computed `IsActive` (not revoked, not expired). |
| `Data/ApplicationDbContext.cs` | `DbSet<RefreshToken>`; unique index on `TokenHash`; FK to user with Cascade; `IsActive` ignored (not a column). |
| `Data/Migrations/..._AddRefreshTokens.cs` | Creates only the new table, its FK and two indexes; no existing table changes. Applied to SqmsDB. |

### Why it is built this way (viva)
- **Only the SHA-256 hash is stored** (64 hex chars): the token goes to the client once and is
  never saved, so someone who reads the database cannot use the tokens.
- **Unique index on `TokenHash`**: refresh looks a token up by its hash (fast), and two rows can
  never share a hash.
- **`RevokedOn` + `ReplacedByTokenHash`** record rotation: each refresh revokes the old row and
  points to its replacement. Presenting an already-revoked token means it was stolen, so the
  user's whole token chain is revoked (Phase 7 task 3).
- **Cascade from user to tokens**: deleting a user removes their tokens. It is the only path
  from AspNetUsers to this table, so SQL Server's multiple-cascade-path rule is not hit
  (unlike Queries, which use Restrict).

### Tests run
| Check | Result |
|---|---|
| Migration history | `InitialCreate`, `AddRefreshTokens` |
| Table columns / FK / indexes in SqmsDB | As designed (`nvarchar(64)` hashes, FK Cascade, unique `IX_RefreshTokens_TokenHash`, `IX_RefreshTokens_UserId`) |
| Insert the same hash twice (in a rolled-back transaction) | Refused by the unique index |
| Delete a user who has 2 tokens (rolled back) | Tokens 2 -> 0 (cascade) |
| Existing data | Unchanged (5 users, 4 queries, 4 responses); MVC app starts, admin and student pages load |

## 2n. Phase 7 task 2: JWT setup, TokenService, login (`Sqms.Api`)

### Files
| File | Purpose |
|---|---|
| `Program.cs` | DbContext; `AddIdentityCore` + roles (no cookies); JWT bearer as the only scheme; services; idempotent seeder. |
| `Auth/JwtSettings.cs` | `Jwt` config section. `Validate()` stops startup if the key is missing, is the public sample value, or is shorter than 32 bytes. |
| `Auth/TokenService.cs` | Creates the 15-minute access token (HS256). Claims: `sub`, `email`, `name`, `jti`, `role`, `departmentId` (staff only). |
| `Auth/RefreshTokenService.cs` | `CreateAsync`: 64 random bytes (base64), stores only the SHA-256 hex hash, 7-day expiry. `Hash()` reused in task 3. |
| `Infrastructure/ClaimsPrincipalExtensions.cs` | `User.ToCurrentUser()` from JWT claims (same `CurrentUser` the Web builds from the cookie). |
| `Dtos/Auth/AuthDtos.cs` | `LoginRequest` (Required, EmailAddress), `AuthResponse`, `UserDto` (no password data). |
| `Controllers/AuthController.cs` | `POST /api/auth/login` (200/400/401), `GET /api/auth/me` (200/401, extra endpoint to check a token). |
| `Sqms.Core/Common/SqmsClaimTypes.cs` | Added `Role = "role"`. |
| Removed | Template `WeatherForecastController` and `WeatherForecast`; `Sqms.Api.http` now has login + me samples. |

### Why it is built this way (viva)
- **`AddIdentityCore`, not `AddIdentity`**: we only need `UserManager` (check password, read
  roles). `AddIdentity` would also add cookie authentication, which the API must not use.
- **Same rules as the MVC login**: one message for unknown e-mail and wrong password; inactive
  users refused only after the correct password (so the message does not reveal accounts).
- **`MapInboundClaims = false`**: claim names stay exactly as written in the token (`sub`,
  `role`), and `RoleClaimType = "role"` makes `[Authorize(Roles = ...)]` work with them.
- **`ClockSkew = 30 s`** instead of the default 5 minutes, so a 15-minute token is not accepted
  for ~20 minutes.
- **Fail fast on a weak key**: the sample key is public (it is in the repository), so tokens
  signed with it could be forged. The real key is in user-secrets.
- **Refresh token**: random, stored only as a hash, returned once. Access token is short-lived
  and checked without a database call; the refresh token is long-lived and checked in the database
  (so it can be revoked).
- **Known limit** (ARCHITECTURE 4): an access token issued before a user is deactivated stays
  valid until it expires (max 15 min); login and refresh refuse inactive users.

### Tests run (HttpClient against the running Api, port 5253)
| Check | Result |
|---|---|
| Start with the sample key / a 13-char key | Refuses to start with a clear message |
| Admin / cs.staff / ali login | 200; role claim Admin / Staff / Student; `departmentId` = 1 for cs.staff only; 15-minute access token; refresh token 7 days |
| Response body | `tokenType, accessToken, accessTokenExpiresOn, refreshToken, refreshTokenExpiresOn, user`; no password hash |
| Wrong password / unknown e-mail | 401, same "Invalid email or password." |
| Empty body / invalid e-mail / malformed JSON | 400 with field messages |
| Inactive user, right password / wrong password | 401 "deactivated" / 401 "Invalid email or password." |
| Stored refresh token | 64-char hash = SHA-256(token); plaintext token never stored; one row per login |
| `/me` with valid admin / staff token | 200 with the right user, role, department |
| `/me` with no token | 401 + `WWW-Authenticate: Bearer`, no redirect |
| Garbage token, role changed to Admin (signature kept), forged with the sample key, `alg=none`, wrong audience, expired 2 min ago | 401 |
| Expired 10 s ago | 200 (inside the 30 s clock skew, as configured) |

Test refresh tokens deleted and sara re-activated afterwards.

## 2o. Phase 7 task 3: refresh with rotation and reuse detection, logout (`Sqms.Api`)

### Files
| File | Purpose |
|---|---|
| `Auth/RefreshTokenService.cs` | `RotateAsync` (refresh), `RevokeAsync` (logout), `RevokeChainAsync` (reuse), `NewToken`, `Hash`. Returns Core's `ServiceResult<RotatedToken>`. |
| `Controllers/AuthController.cs` | `POST /api/auth/refresh` (anonymous: 200 / 400 / 401), `POST /api/auth/logout` (needs access token: 204 / 400 / 401); login and refresh share `BuildResponse`. |
| `Dtos/Auth/AuthDtos.cs` | `RefreshTokenRequest` (`RefreshToken` required). |
| `Sqms.Api.http` | Refresh and logout samples. |

### Refresh rules, in order
| Token state | Answer |
|---|---|
| Hash not found | 401 "Invalid refresh token." |
| Revoked, no successor (logged out) | 401 "has been revoked" |
| Revoked, has a successor (already used) | **Reuse**: revoke every newer token in its chain; 401 "already been used ... signed out" |
| Expired | 401 "has expired" |
| User deactivated | Revoke it; 401 "deactivated" |
| Otherwise | Revoke it, set `ReplacedByTokenHash` = new hash, store new token; 200 with new access + refresh token |

### Why it is built this way (viva)
- **Rotation makes each refresh token single-use**, so a stolen copy is only useful until the
  real client refreshes, and using it is detected.
- **Reuse revokes the chain, not all of the user's tokens**: the `ReplacedByTokenHash` links are
  followed from the reused token to the newest, so that login session (thief and real user) is
  signed out, while the user's other devices keep working.
- **Atomic rotation**: the old row is revoked with `UPDATE ... WHERE RevokedOn IS NULL`
  (`ExecuteUpdateAsync`) inside a transaction with the insert of the new row. If two requests
  send the same token at once, only one can update it; the other is treated as reuse.
  Consequence: a client that fires two refreshes at the same moment is signed out (safe side).
- **Role and department are re-read at refresh**, so admin changes reach the next access token.
- **Logout needs an access token and only revokes the caller's own refresh token**; it answers
  204 for any token (unknown, someone else's, already revoked), so it reveals nothing. The access
  token itself cannot be revoked (it is not stored) and stays valid until it expires (15 min).

### Tests run (HttpClient against the running Api)
| Check | Result |
|---|---|
| Refresh R1 -> R2 -> R3 | 200 each time; new refresh and access tokens; R1 revoked with `ReplacedByTokenHash` = hash(R2); new access token works |
| Reuse R1 after R3 exists | 401 "already used"; R3 revoked too; R3 then refused |
| Same user's other session during the attack | Still refreshes (200) |
| Unknown token / empty body | 401 / 400 "Refresh token is required." |
| Expired token | 401 "has expired" |
| Deactivated user | 401 "deactivated"; token revoked |
| Admin moves cs.staff to department 2, then refresh | New token and response show `departmentId` 2 |
| Logout: no access token / empty body | 401 / 400 |
| Logout someone else's token / unknown token / own token / own token again | 204 / 204 / 204 (revoked) / 204; the other user's token still works |
| Refresh after logout | 401 "has been revoked" |
| Access token after logout | Still 200 until it expires (documented limit) |
| Same token sent twice in parallel | One 200, one 401; no active token left (loser treated as reuse) |

Test tokens deleted and users restored afterwards.

## 2p. Phase 7 task 4: 401/403 for /api paths (`Sqms.Api/Program.cs`)

### What changed
| Piece | Effect |
|---|---|
| `JwtBearerEvents.OnChallenge` | 401 with `application/problem+json`: "access token required" (none sent), "invalid", or "expired, use /api/auth/refresh"; keeps `WWW-Authenticate: Bearer`. |
| `JwtBearerEvents.OnForbidden` | 403 with ProblemDetails "Your role is not allowed to use this endpoint." |
| `AddProblemDetails` + `UseStatusCodePages` | Other empty error responses (404 unknown route, 405 wrong method) become ProblemDetails JSON. |
| `UseExceptionHandler` | Unhandled exception -> 500 ProblemDetails, without the exception message. |
| Removed `UseHttpsRedirection` | The API never answers with a redirect. |

### Why it is built this way (viva)
- **Never a redirect**: the API has no cookie authentication, so there is no login page to
  redirect to; 401 means "log in / send a token", 403 means "logged in, but your role may not".
- **JSON bodies** let the client (and Postman tests) check *why* a request failed, not only the
  status code; all errors share one shape (ProblemDetails, RFC 9457).
- **No HTTPS redirect for an API**: by the time a client gets a 307 it has already sent its token
  over plain HTTP, and many API clients do not follow redirects (Microsoft's guidance). In
  production the API would listen on HTTPS only.
- **Ownership is still 404, not 403** (CLAUDE.md): 403 is only for "this role may not use this
  endpoint"; someone else's query will return 404 in Phase 8.

### Tests run (with a temporary admin-only test controller, deleted afterwards)
| Check | Result |
|---|---|
| No token / garbage token / expired token / logout without token | 401 `application/problem+json` with the matching detail, `WWW-Authenticate: Bearer`, no `Location` |
| Student token on an admin-only endpoint | 403 ProblemDetails |
| Admin token on it | 200 |
| Unknown route / GET on the login route | 404 / 405 ProblemDetails |
| Empty login body / malformed JSON | 400 ProblemDetails with errors |
| Exception in an action | 500 ProblemDetails; the exception message is not in the body |
| Login, `/me` with a valid token | Still 200 |
| After deleting the test controller | Its routes return 404 |

## 2q. Phase 8 task 1: DTOs (`Sqms.Api/Dtos/Queries`)

### Files
| File | Purpose |
|---|---|
| `QueryDtos.cs` | Requests: `CreateQueryRequest`, `UpdateStatusRequest`, `CreateResponseRequest`. Responses: `QueryListItemDto`, `QueryDetailsDto`, `ResponseDto`. |
| `QueryMappings.cs` | `ToListItemDto`, `ToDetailsDto`, `ToDto` (entity -> DTO), written field by field. |
| `Program.cs` | `JsonStringEnumConverter` (enums as names); `AllowInputFormatterExceptionMessages = false`. |

### Validation on the request DTOs
| DTO | Rules |
|---|---|
| `CreateQueryRequest` | Title Required, max 200; Description Required, max 4000; CategoryId Required, `Range(1, int.MaxValue)`; Priority Required, `EnumDataType(QueryPriority)` |
| `UpdateStatusRequest` | Status Required, `EnumDataType(QueryStatus)` |
| `CreateResponseRequest` | Message Required, max 4000; IsInternalNote (default false; only staff may set it, checked by the service) |

### Why it is built this way (viva)
- **DTOs only, never entities**: the DTOs decide exactly what goes over the wire. Users appear
  only as id + name, so no `PasswordHash`, security stamp or e-mail can leak.
- **Nullable `int?` / enum `?` with `[Required]`**: a missing field fails validation instead of
  silently becoming `0` / `Low` / `Submitted`.
- **`EnumDataType`**: JSON numbers are accepted, but an undefined one (`"status": 99`) is a 400 with
  a clear message (SPEC: status must be one of the five values).
- **Enums as names** in JSON (`"InProgress"`) for readable responses and Postman tests.
- **No type names in errors**: an unreadable value (`"status": "Done"`) is a 400 with "The input was not valid."
- **Two layers**: the DTOs check shape and format; `QueryService` checks the rules (category exists,
  legal transition, ownership).

### Tests run (temporary echo controller, deleted afterwards)
| Check | Result |
|---|---|
| Valid create, priority as `"High"` or `2` | 200; echoed back as `"High"` |
| Empty create body | 400 listing Title, Description, CategoryId, Priority required |
| `categoryId: 0` / `priority: 7` / `priority: "Urgent"` / 201-char title | 400 with the field's message ("Urgent": "The input was not valid.") |
| Status `"InProgress"` / `3` / `99` / `"Done"` / missing | 200 / 200 (`"Resolved"`) / 400 / 400 / 400 |
| Response with and without `isInternalNote`, empty message | 200 (defaults to false) / 400 |
| Mapping of seeded query 3 | List and details fields as designed; status/priority as names; student, category, department and handler names; 3 replies with staff/student and internal-note flags |
| Sensitive fields in the JSON | None (no passwordHash, securityStamp, normalizedEmail) |

## 2r. Phase 8 task 2: query endpoints (`Sqms.Api/Controllers/QueriesController.cs`)

### Endpoints (SPEC 4)
| Endpoint | Verb | Roles | Success | Failures |
|---|---|---|---|---|
| `/api/queries?status=&priority=&departmentId=` | GET | Staff, Admin | 200 list | 401, 403 (student) |
| `/api/queries/{id}` | GET | owner Student, Staff (own dept), Admin | 200 details | 401, 404 (missing or not visible) |
| `/api/queries` | POST | Student | 201 + `Location` | 400, 401, 403 |
| `/api/queries/{id}/status` | PUT | Staff (own dept), Admin | 204 | 400 (illegal transition), 401, 403, 404 |
| `/api/queries/{id}/responses` | POST | owner Student, Staff (own dept) | 201 + `Location` | 400 (Closed, note by student), 401, 403 (admin), 404 |
| `/api/queries/{id}` | DELETE | Admin | 204 | 401, 403, 404 |

`Program.cs` registers `QueryService` (the same class the MVC app uses).

### Why it is built this way (viva)
- **One set of rules for both apps**: the controller checks only the *role* per endpoint
  (`[Authorize(Roles = ...)]`, wrong role -> 403). Visibility, ownership, department, transitions,
  reopen-once, Closed and internal-note rules are all in `QueryService`, already tested through MVC.
- **`ErrorResult`**: one place maps service results to status codes: NotFound -> 404,
  Invalid -> 400 with the reason, Forbidden -> 403.
- **404, not 403, for other people's queries**: same as MVC, ids cannot be probed.
- **Server-controlled fields**: status, owner and date of a new query are set by the service;
  extra fields in the body (`status`, `studentId`) are ignored because the DTO does not have them.
- **201 Created** returns the new resource and a `Location` header (`CreatedAtAction`).
- **Staff `departmentId` filter cannot widen access**: `VisibleTo` limits staff to their own department first.
- Following SPEC's table, students cannot change status or delete through the API (MVC still lets
  them close/reopen and delete while Submitted).

### Tests run (all five demo accounts)
| Check | Result |
|---|---|
| List: admin / cs.staff / cs.staff asking for dept 2 / filters / student / no token | ids 1-4 / 2,4 / none / match DB / 403 / 401 |
| Details: own / other student's / other department / admin / 9999 | 200 / 404 / 404 / 200 / 404 |
| Internal note on query 3 | Student sees 2 replies, 0 notes; staff of the dept sees 3, 1 note |
| Create: student / staff / admin / category 999 / empty body | 201 + working `Location` / 403 / 403 / 400 / 400 |
| Create with `status: Closed`, `studentId` in body | Ignored: Submitted, owner = caller |
| Status: student / other dept / skip Assigned -> Resolved / -> InProgress / staff -> Closed / 99 / -> Resolved / admin -> Closed | 403 / 404 / 400 / 204 (handler set) / 400 / 400 / 204 / 204 |
| Reply: owner / student note / staff note / other student / other dept / admin / on Closed / empty | 201 / 400 / 201 (hidden from student) / 404 / 404 / 403 / 400 / 400 |
| Delete: student / staff / admin (query with a reply) / 9999 | 403 / 403 / 204, replies cascade, then 404 / 404 |

Test data removed and seed queries restored exactly afterwards.

## 2s. Phase 8 task 3: role + ownership + department checks, status codes

Every endpoint was called by every kind of caller against the four seeded queries.
Expected codes were written down first (from SPEC 4); each mutating call was undone before
the next one, so every cell starts from the same seed data. No code changes were needed.

Seed: q1 = ali, Submitted, no department | q2 = ali, Assigned, CS | q3 = sara, InProgress,
Examinations (has an internal note) | q4 = sara, Resolved, CS. cs = cs.staff (CS), ex = exam.staff (Examinations).

| Case | anon | ali | sara | cs | ex | admin |
|---|---|---|---|---|---|---|
| GET list | 401 | 403 | 403 | 200 (q2, q4) | 200 (q3) | 200 (all) |
| GET q1 | 401 | 200 | 404 | 404 | 404 | 200 |
| GET q2 | 401 | 200 | 404 | 200 | 404 | 200 |
| GET q3 | 401 | 404 | 200 | 404 | 200 | 200 |
| GET q4 | 401 | 404 | 200 | 200 | 404 | 200 |
| GET q9999 | 401 | 404 | 404 | 404 | 404 | 404 |
| POST create | 401 | 201 | 201 | 403 | 403 | 403 |
| PUT q1 Submitted -> InProgress | 401 | 403 | 403 | 404 | 404 | 400 |
| PUT q2 Assigned -> InProgress | 401 | 403 | 403 | 204 | 404 | 204 |
| PUT q3 InProgress -> Resolved | 401 | 403 | 403 | 404 | 204 | 204 |
| PUT q4 Resolved -> Closed | 401 | 403 | 403 | 400 | 404 | 204 |
| PUT q9999 | 401 | 403 | 403 | 404 | 404 | 404 |
| POST reply q1 | 401 | 201 | 404 | 404 | 404 | 403 |
| POST reply q2 | 401 | 201 | 404 | 201 | 404 | 403 |
| POST reply q3 | 401 | 404 | 201 | 404 | 201 | 403 |
| POST reply q4 | 401 | 404 | 201 | 201 | 404 | 403 |
| POST internal note q2 | 401 | 400 | 404 | 201 | 404 | 403 |
| DELETE a new query (created by ali) | 401 | 403 | 403 | 403 | 403 | 204 |
| DELETE q9999 | 401 | 403 | 403 | 403 | 403 | 404 |

**Result: 114 / 114 cells as expected; every 4xx has a ProblemDetails JSON body.**

How to read it (viva):
- **401** = no valid token. **403** = this *role* may not use the endpoint (student listing,
  staff/admin creating, student changing status or deleting, admin replying).
- **404** = the caller's role is allowed, but the query is not theirs / not their department
  (or does not exist). It is never 403, so a caller cannot tell "exists but not yours" from "missing".
- **400** = allowed and visible, but the business rule says no (admin cannot skip Submitted ->
  InProgress, staff cannot close, students cannot add internal notes).

Extra checks:
| Check | Result |
|---|---|
| Expired admin token | 401 |
| ali's token edited to `role: Admin`, DELETE q1 | 401 (signature check); q1 not deleted |
| cs.staff's token edited to `departmentId: 2`, GET q3 | 401 |
| Deactivated user: old access token / refresh / login | 200 (documented limit, max 15 min) / 401 / 401 |

Note: in the first run the admin "DELETE q1" cell really deleted seeded query 1 and the test's
restore step could not recreate it. It was re-inserted with its original id and values, and the
test was changed to delete a throwaway query instead; the second run above is clean.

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
- `docs/CODE-EXPLANATION.md` (untracked) is an older long-form walkthrough
  frozen at commit `b9fd4d5`; this file is the current one.
- On this machine Git Bash hits fork errors under load; run test scripts from PowerShell.
- `dotnet-ef` tool is 9.0.17 (packages are EF Core 10). It works but warns;
  `dotnet tool update -g dotnet-ef` removes the warning.
