// Builds the Assignment 3 (MVC) report for SQMS as a .docx.
// Usage: node build-report.js <repoRoot> <outFile>
// Screenshots are read from <repoRoot>/docs/report/screenshots/<name>.png when present;
// otherwise a clearly marked placeholder is inserted, so the script can simply be re-run.
const fs = require('fs');
const path = require('path');
const {
  Document, Packer, Paragraph, TextRun, HeadingLevel, AlignmentType, Table, TableRow, TableCell,
  WidthType, ShadingType, BorderStyle, ImageRun, PageBreak, Header, Footer, PageNumber,
  LevelFormat, TableOfContents, PageOrientation, SectionType, VerticalAlign,
} = require('docx');

const repo = process.argv[2];
const out = process.argv[3];
const shotDir = path.join(repo, 'docs', 'report', 'screenshots');
const FONT = 'Calibri';
const CONTENT_W = 9026; // A4 width 11906 - 2 x 1440 margins (DXA)
let missingShots = [];

// Cover-page authors come from docs/report/authors.json (git-ignored, so names and
// enrollment numbers are not published). Format: [{"name": "...", "enrollmentNo": "..."}]
const authorsFile = path.join(repo, 'docs', 'report', 'authors.json');
const authors = fs.existsSync(authorsFile)
  ? JSON.parse(fs.readFileSync(authorsFile, 'utf8'))
  : [{ name: '[Name]', enrollmentNo: '[Enrollment No.]' }];

// ---------- helpers ----------
const P = (text, opts = {}) => new Paragraph({
  spacing: { after: 120, line: 276 }, ...opts,
  children: (Array.isArray(text) ? text : [text]).map(t => typeof t === 'string' ? new TextRun(t) : t),
});
const B = t => new TextRun({ text: t, bold: true });
const I = t => new TextRun({ text: t, italics: true });
const C = t => new TextRun({ text: t, font: 'Consolas', size: 20 });
const H1 = t => new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(t)] });
const H2 = t => new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(t)] });
const H3 = t => new Paragraph({ heading: HeadingLevel.HEADING_3, children: [new TextRun(t)] });
const bullets = (items, level = 0) => items.map(it => new Paragraph({
  numbering: { reference: 'bullets', level }, spacing: { after: 60, line: 276 },
  children: (Array.isArray(it) ? it : [it]).map(t => typeof t === 'string' ? new TextRun(t) : t),
}));
const numbered = items => items.map(it => new Paragraph({
  numbering: { reference: 'numbers', level: 0 }, spacing: { after: 60, line: 276 },
  children: (Array.isArray(it) ? it : [it]).map(t => typeof t === 'string' ? new TextRun(t) : t),
}));
const pageBreak = () => new Paragraph({ children: [new PageBreak()] });

const border = { style: BorderStyle.SINGLE, size: 4, color: 'BFC7D5' };
const borders = { top: border, bottom: border, left: border, right: border };
function table(headers, rows, widths, total = CONTENT_W) {
  const cell = (content, w, head) => new TableCell({
    borders, width: { size: w, type: WidthType.DXA },
    shading: head ? { fill: '1F3A68', type: ShadingType.CLEAR, color: 'auto' } : undefined,
    margins: { top: 60, bottom: 60, left: 100, right: 100 },
    children: [new Paragraph({ spacing: { after: 0 }, children:
      (Array.isArray(content) ? content : [content]).map(t => typeof t === 'string'
        ? new TextRun({ text: t, bold: head, color: head ? 'FFFFFF' : undefined, size: 19 }) : t) })],
  });
  return new Table({
    width: { size: total, type: WidthType.DXA }, columnWidths: widths,
    rows: [
      new TableRow({ tableHeader: true, children: headers.map((h, i) => cell(h, widths[i], true)) }),
      ...rows.map((r, ri) => new TableRow({ children: r.map((c, i) => {
        const tc = cell(c, widths[i], false);
        return ri % 2 === 1 ? new TableCell({ ...tc.options, borders, width: { size: widths[i], type: WidthType.DXA },
          shading: { fill: 'F2F5FA', type: ShadingType.CLEAR, color: 'auto' },
          margins: { top: 60, bottom: 60, left: 100, right: 100 },
          children: [new Paragraph({ spacing: { after: 0 }, children:
            (Array.isArray(c) ? c : [c]).map(t => typeof t === 'string' ? new TextRun({ text: t, size: 19 }) : t) })] }) : tc;
      }) })),
    ],
  });
}
const spacer = () => new Paragraph({ spacing: { after: 120 }, children: [] });

// PNG size from the IHDR chunk (no image library needed).
function pngSize(file) {
  const b = fs.readFileSync(file);
  return { w: b.readUInt32BE(16), h: b.readUInt32BE(20), data: b };
}
function image(file, maxW, maxH) {
  const { w, h, data } = pngSize(file);
  const scale = Math.min(maxW / w, maxH / h, 1);
  return new ImageRun({ type: 'png', data, transformation: { width: Math.round(w * scale), height: Math.round(h * scale) } });
}
const caption = t => new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 60, after: 240 },
  children: [new TextRun({ text: t, italics: true, size: 19, color: '444444' })] });

// One screenshot: image if the file exists, otherwise a placeholder box.
let figNo = 1;
function shot(name, title, what) {
  const file = path.join(shotDir, name + '.png');
  const cap = `Figure ${++figNo}: ${title}`;
  if (fs.existsSync(file)) {
    return [new Paragraph({ alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120 }, children: [image(file, 600, 400)] }), caption(cap)];
  }
  missingShots.push(name);
  return [
    new Paragraph({
      alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120, after: 0 },
      border: { top: { style: BorderStyle.DASHED, size: 8, color: 'C0392B', space: 8 }, bottom: { style: BorderStyle.DASHED, size: 8, color: 'C0392B', space: 8 },
        left: { style: BorderStyle.DASHED, size: 8, color: 'C0392B', space: 8 }, right: { style: BorderStyle.DASHED, size: 8, color: 'C0392B', space: 8 } },
      children: [new TextRun({ text: `[SCREENSHOT PENDING: ${name}.png]`, bold: true, color: 'C0392B' }),
        new TextRun({ text: ' ' + what, color: '666666', size: 19 })],
    }),
    caption(cap),
  ];
}

// ---------- content ----------
const cover = [
  new Paragraph({ spacing: { before: 2400, after: 120 }, alignment: AlignmentType.CENTER,
    children: [new TextRun({ text: 'Visual Programming (CSC 313)', size: 28, color: '555555' })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 120 },
    children: [new TextRun({ text: 'Assignment No. 3', size: 32, bold: true, color: '1F3A68' })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 240 },
    children: [new TextRun({ text: 'Student Query Management System (SQMS)', size: 48, bold: true, font: FONT })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 1200 },
    children: [new TextRun({ text: 'Part 1: ASP.NET Core MVC Web Application', size: 30, color: '333333' })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 160 },
    children: [new TextRun({ text: 'Group members', size: 26, bold: true })] }),
  new Table({
    width: { size: 6000, type: WidthType.DXA }, columnWidths: [3400, 2600], alignment: AlignmentType.CENTER,
    rows: [
      ['Name', 'Enrollment No.'],
      ...authors.map(a => [a.name, a.enrollmentNo]),
    ].map((r, i) => new TableRow({ children: r.map((t, j) => new TableCell({
      borders, width: { size: [3400, 2600][j], type: WidthType.DXA },
      shading: i === 0 ? { fill: '1F3A68', type: ShadingType.CLEAR, color: 'auto' } : undefined,
      margins: { top: 80, bottom: 80, left: 120, right: 120 },
      children: [new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 0 },
        children: [new TextRun({ text: t, bold: i === 0, color: i === 0 ? 'FFFFFF' : undefined, size: 22 })] })],
    })) })),
  }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { before: 1200 },
    children: [new TextRun({ text: 'Submission and viva: 21 December 2026', size: 22, color: '555555' })] }),
  new Paragraph({ alignment: AlignmentType.CENTER,
    children: [new TextRun({ text: 'Technology: ASP.NET Core MVC (.NET 10), Entity Framework Core 10, SQL Server, Bootstrap 5', size: 20, color: '555555' })] }),
  pageBreak(),
  new Paragraph({ spacing: { after: 160 }, children: [new TextRun({ text: 'Contents', size: 32, bold: true, color: '1F3A68' })] }),
  new TableOfContents('Contents', { hyperlink: true, headingStyleRange: '1-2' }),
  pageBreak(),
];

const problem = [
  H1('1. Problem description'),
  P('At a university, student questions about admissions, fees, exams, results, hostels and timetables travel through e-mails, phone calls and paper applications. Requests get lost, nobody knows who is responsible for answering, and students cannot see what is happening with their request.'),
  P('The Student Query Management System (SQMS) replaces this with one web application: students submit queries and follow their progress, staff of the responsible department answer them, and an administrator assigns queries to departments and monitors the whole process. Every query follows a fixed lifecycle and every reply is kept as a conversation, so the history of a request is always visible to the people allowed to see it.'),
  H2('1.1 Roles'),
  table(['Role', 'What the role can do'], [
    ['Student', 'Registers, submits queries, tracks their status, reads replies and adds follow-ups, closes or reopens (once) a resolved query, edits or deletes a query while it is still Submitted.'],
    ['Staff', 'Belongs to one department. Sees and answers only that department\'s queries, moves them to In Progress and Resolved, and adds internal notes that students never see.'],
    ['Administrator', 'Manages users (including assigning staff to departments), departments and categories; assigns or reassigns queries to departments; can close any query; sees a dashboard of counts.'],
  ], [1800, 7226]),
  spacer(),
  H2('1.2 Query lifecycle'),
  P('Submitted → Assigned → In Progress → Resolved → Closed. Who may make each move is enforced in one place (QueryService), for every role:'),
  table(['Transition', 'Who', 'Notes'], [
    ['Submitted → Assigned', 'Admin', 'By assigning a department. Reassigning clears the staff handler and sets the status back to Assigned.'],
    ['Assigned → In Progress', 'Staff (own department)', 'The staff member who starts work becomes the handler.'],
    ['In Progress → Resolved', 'Staff (own department)', 'The student is then asked to close or reopen.'],
    ['Resolved → Closed', 'Student (owner)', 'The student accepts the answer.'],
    ['Resolved → In Progress', 'Student (owner)', 'Reopen, allowed only once (WasReopened flag).'],
    ['Any open status → Closed', 'Admin', 'Admin may close any query that is not already Closed.'],
  ], [2600, 2100, 4326]),
  spacer(),
  P('Every query also has a priority: Low, Medium or High.'),
];

const features = [
  H1('2. Features completed'),
  P('All functional requirements of sections 5.1 to 5.4 and all validation and security requirements of section 8 of the assignment brief are implemented. Each item below was tested against the running application (see section 6).'),
  H2('2.1 Authentication and authorization (brief 5.1)'),
  table(['Requirement', 'How it is implemented', 'Status'], [
    ['Registration (students only)', 'AccountController.Register always creates the Student role; staff and admins are created only by the admin.', 'Done'],
    ['Login with username and password', 'ASP.NET Core Identity with cookie authentication; login by e-mail. Unknown e-mail and wrong password give the same message, so e-mails cannot be probed.', 'Done'],
    ['Passwords not stored as plain text', 'Identity stores a salted PBKDF2 hash in AspNetUsers.PasswordHash; the application never reads or returns it.', 'Done'],
    ['Pages limited by role', '[Authorize(Roles = ...)] on QueriesController (Student), StaffController (Staff) and AdminController (Admin).', 'Done'],
    ['Students see only their own queries, staff only their department', 'QueryService.VisibleTo filters every read and write. Someone else\'s query returns 404 Not Found (never 403), so ids cannot be probed.', 'Done'],
    ['Seeded administrator', 'DbSeeder creates roles, the admin, departments, categories and demo data on start (only what is missing).', 'Done'],
    ['Inactive users blocked', 'Checked at login; deactivating a user also changes their security stamp, which ends an open session within one minute.', 'Done'],
  ], [2500, 5526, 1000]),
  spacer(),
  H2('2.2 Student module (brief 5.2)'),
  table(['Requirement', 'Page / action', 'Status'], [
    ['Submit a query (title, category, description, priority)', 'Queries/Create', 'Done'],
    ['List of my queries with status, date and department', 'Queries/Index', 'Done'],
    ['Open a query with the full conversation', 'Queries/Details (internal notes removed in the SQL query itself)', 'Done'],
    ['Follow-up message while not Closed', 'Queries/Reply', 'Done'],
    ['Close or reopen (once) a Resolved query', 'Queries/Close, Queries/Reopen', 'Done'],
    ['Edit or delete only while Submitted', 'Queries/Edit, Queries/Delete (POST only)', 'Done'],
  ], [4200, 3826, 1000]),
  spacer(),
  H2('2.3 Staff module (brief 5.3)'),
  table(['Requirement', 'Page / action', 'Status'], [
    ['Department queries with status and priority filters', 'Staff/Index (GET filter form)', 'Done'],
    ['Open a query, reply, change status', 'Staff/Details, Staff/Reply, Staff/ChangeStatus', 'Done'],
    ['Internal note the student cannot see', '"Internal note" checkbox on the reply form', 'Done'],
    ['Count of open queries on the staff home page', 'Home/Index: open (Assigned + In Progress), with Assigned and In Progress cards', 'Done'],
  ], [4200, 3826, 1000]),
  spacer(),
  H2('2.4 Administrator module (brief 5.4)'),
  table(['Requirement', 'Page / action', 'Status'], [
    ['Add, edit and deactivate users; assign staff to departments', 'Admin/Users, CreateUser, EditUser, SetActive', 'Done'],
    ['Add, edit and delete departments and categories', 'Admin/Departments, Admin/Categories (delete blocked while in use)', 'Done'],
    ['View all queries; assign or reassign to a department', 'Admin/Queries (filters), Admin/QueryDetails, Admin/Assign', 'Done'],
    ['Dashboard: queries per status and per department', 'Admin/Index', 'Done'],
    ['Close any query (lifecycle rule)', 'Admin/CloseQuery', 'Done'],
  ], [4200, 3826, 1000]),
  spacer(),
  H2('2.5 Validation and security (brief 8)'),
  ...bullets([
    [B('Data annotations on every form model: '), 'Required, StringLength, EmailAddress, Range, Compare (password confirmation), plus role-dependent rules with IValidatableObject (registration number required for students, department required for staff). Range(1, int.MaxValue) on the category and department ids rejects a forged 0 or negative id before any database lookup. Messages are shown under each field and checked in the browser too (jQuery validation). Invalid enum values are rejected by model binding and again by the service.'],
    [B('ModelState.IsValid '), 'is checked in every POST action that receives input (22 POST actions; Logout takes no input).'],
    [B('[ValidateAntiForgeryToken] '), 'on all 22 POST actions; all forms are built with tag helpers so the token is added automatically.'],
    [B('Ownership: '), 'a student changing the id in the URL gets 404 for any query that is not theirs; staff get 404 for any query outside their department.'],
    [B('No secrets in source: '), 'the connection string uses Windows authentication (no password); the demo password can be overridden with user-secrets (Seed:DemoPassword); the API signing key lives in user-secrets.'],
  ]),
  H2('2.6 Non-functional requirements (brief 9)'),
  ...bullets([
    'Consistent Bootstrap 5 interface with a shared _Layout.cshtml and a role-based menu.',
    'Dependency injection for ApplicationDbContext and the services (QueryService, CatalogService, AdminService).',
    'Business rules are in one service layer, so controllers stay small and the same rules will be reused by the Web API in Assignment 4.',
    'The application runs after "dotnet ef database update" without code changes; the seeder fills the demo data.',
  ]),
  H2('2.7 Bonus features (brief 11)'),
  table(['Bonus', 'How it is implemented', 'Status'], [
    ['Charts on the administrator dashboard', 'Admin/Index draws a doughnut chart (queries per status) and a bar chart (open and total queries per department) with Chart.js. The numbers come from the same view model as the cards and the table, serialized into the page with Json.Serialize, so no extra request is needed. Chart.js is a local file in wwwroot/lib, so the page also works offline.', 'Done'],
    ['In-app notification when a query status changes', 'A Notifications table (migration AddNotifications). QueryService adds a notification for the student in the same SaveChanges as the status change, whenever staff or the admin change the status or the admin assigns the query (also through the Web API, which uses the same service). A view component in the navbar shows the unread count on every page load; the Notifications page lists them and a POST button (with antiforgery token) marks them as read. No WebSockets are needed.', 'Done'],
  ], [2500, 5526, 1000]),
  spacer(),
];

const T = (rows) => table(['Column', 'Type', 'Null', 'Key / notes'], rows, [2300, 1700, 800, 4226]);
const database = [
  H1('3. Database design'),
  P(['The database ', B('SqmsDB'), ' (SQL Server) is created by the EF Core migrations in Sqms.Core/Data/Migrations: ', C('InitialCreate'), ' (the tables below), ', C('AddRefreshTokens'), ' (used by the Web API in Assignment 4) and ', C('AddNotifications'), ' (bonus). Every table has a primary key and every reference has a foreign key. Strings have explicit lengths so no column is nvarchar(max) unless Identity requires it.']),
  P('The brief\'s "Users" table is implemented with ASP.NET Core Identity: AspNetUsers holds the user (with our extra columns FullName, RegistrationNo, DepartmentId, IsActive) and the role is stored in AspNetRoles / AspNetUserRoles. This gives salted password hashing, lockout and security stamps without writing our own security code.'),
  H2('3.1 ER diagram'),
  P('The ER diagram is on the next page (landscape, for readability).'),
];

const tableDescriptions = [
  H2('3.2 Table descriptions'),
  H3('AspNetUsers (ApplicationUser)'),
  P('All users: students, staff and admins. Identity columns (UserName, NormalizedEmail, PasswordHash, SecurityStamp, LockoutEnd, ...) are managed by Identity; only the SQMS columns and the main Identity columns are listed.'),
  T([
    ['Id', 'nvarchar(450)', 'No', 'PK (GUID string, set by Identity)'],
    ['FullName', 'nvarchar(100)', 'No', 'Display name'],
    ['Email / UserName', 'nvarchar(256)', 'Yes', 'Login name (e-mail); unique (RequireUniqueEmail)'],
    ['PasswordHash', 'nvarchar(max)', 'Yes', 'Salted hash written by Identity; never shown or returned'],
    ['RegistrationNo', 'nvarchar(30)', 'No', 'Students only (empty for staff/admin)'],
    ['DepartmentId', 'int', 'Yes', 'FK → Departments.Id; set for staff only; on delete Restrict'],
    ['IsActive', 'bit', 'No', 'Deactivated users cannot log in'],
    ['SecurityStamp', 'nvarchar(max)', 'Yes', 'Changed when the admin edits/deactivates a user, which ends their old session'],
  ]),
  spacer(),
  H3('AspNetRoles and AspNetUserRoles'),
  P('Three roles are seeded: Admin, Staff, Student. AspNetUserRoles links a user to a role (composite PK UserId + RoleId, both FKs, on delete Cascade). Each SQMS user has exactly one role.'),
  H3('Departments'),
  T([
    ['Id', 'int', 'No', 'PK, identity'],
    ['Name', 'nvarchar(100)', 'No', 'Unique index (no duplicate names)'],
    ['Description', 'nvarchar(500)', 'Yes', ''],
  ]),
  spacer(),
  H3('QueryCategories'),
  T([
    ['Id', 'int', 'No', 'PK, identity'],
    ['Name', 'nvarchar(100)', 'No', 'Unique index'],
  ]),
  spacer(),
  H3('Queries'),
  T([
    ['Id', 'int', 'No', 'PK, identity'],
    ['Title', 'nvarchar(200)', 'No', ''],
    ['Description', 'nvarchar(4000)', 'No', ''],
    ['Status', 'int', 'No', 'Enum: 0 Submitted, 1 Assigned, 2 InProgress, 3 Resolved, 4 Closed'],
    ['Priority', 'int', 'No', 'Enum: 0 Low, 1 Medium, 2 High'],
    ['CreatedOn', 'datetime2', 'No', 'Stored in UTC, shown in local time'],
    ['WasReopened', 'bit', 'No', 'Set when the student reopens; blocks a second reopen'],
    ['StudentId', 'nvarchar(450)', 'No', 'FK → AspNetUsers.Id (owner); on delete Restrict'],
    ['CategoryId', 'int', 'No', 'FK → QueryCategories.Id; on delete Restrict'],
    ['DepartmentId', 'int', 'Yes', 'FK → Departments.Id; null until assigned; on delete Restrict'],
    ['AssignedStaffId', 'nvarchar(450)', 'Yes', 'FK → AspNetUsers.Id (staff handling it); on delete Restrict'],
  ]),
  spacer(),
  H3('QueryResponses'),
  T([
    ['Id', 'int', 'No', 'PK, identity'],
    ['QueryId', 'int', 'No', 'FK → Queries.Id; on delete Cascade (replies are deleted with their query)'],
    ['ResponderId', 'nvarchar(450)', 'No', 'FK → AspNetUsers.Id (student or staff who wrote it); on delete Restrict'],
    ['Message', 'nvarchar(4000)', 'No', ''],
    ['IsInternalNote', 'bit', 'No', 'Staff-only note; filtered out in SQL for students'],
    ['CreatedOn', 'datetime2', 'No', 'UTC'],
  ]),
  spacer(),
  H3('Notifications (bonus)'),
  T([
    ['Id', 'int', 'No', 'PK, identity'],
    ['UserId', 'nvarchar(450)', 'No', 'FK → AspNetUsers.Id (the student told about the change); on delete Cascade'],
    ['QueryId', 'int', 'No', 'FK → Queries.Id (the query it is about); on delete Cascade'],
    ['Message', 'nvarchar(300)', 'No', 'e.g. Your query "Fee refund" is now InProgress.'],
    ['IsRead', 'bit', 'No', 'Index on (UserId, IsRead) for the navbar unread count'],
    ['CreatedOn', 'datetime2', 'No', 'UTC'],
  ]),
  spacer(),
  H2('3.3 Delete rules'),
  P('Queries reference AspNetUsers twice (StudentId and AssignedStaffId) and QueryResponses references it again. SQL Server refuses a table that can be reached by more than one cascade path, so every foreign key from Queries and QueryResponses to users, departments and categories uses Restrict (NO ACTION). The application therefore blocks deleting a department or category that is still in use with a clear message, and the database refuses it as a second line of defence. Replies cascade with their query, and notifications cascade with their query or their user: each table has only one cascade path to Notifications (Queries → AspNetUsers is Restrict), so SQL Server accepts it.'),
  H2('3.4 Seed data'),
  table(['Account', 'Role', 'Department'], [
    ['admin@sqms.local', 'Admin', '-'],
    ['cs.staff@sqms.local', 'Staff', 'Computer Science'],
    ['exam.staff@sqms.local', 'Staff', 'Examinations'],
    ['ali@sqms.local', 'Student', '-'],
    ['sara@sqms.local', 'Student', '-'],
  ], [3600, 2000, 3426]),
  spacer(),
  P(['Demo password for all seeded accounts: ', B('Pass@123'), ' (demo only; it can be changed with ', C('dotnet user-secrets set "Seed:DemoPassword" "<password>" --project Sqms.Web'), ' before the database is first seeded). The seeder also adds 4 departments, 5 categories and sample queries in every status with replies, including one internal note.']),
];

const screenshots = [
  H1('4. Screenshots'),
  P('Main pages for each role, taken from the running application with the seeded demo data.'),
  H2('4.1 Public pages and authentication'),
  ...shot('01-home-anonymous', 'Home page (not logged in)', 'http://localhost:5165/ while logged out.'),
  ...shot('02-register-validation', 'Student registration with validation messages', '/Account/Register, click Register with empty fields.'),
  ...shot('03-login', 'Login page', '/Account/Login.'),
  ...shot('04-login-deactivated', 'Login refused for a deactivated account', 'Optional: deactivate a user as admin, then try to log in as them.'),
  ...shot('05-access-denied', 'Access denied (student opening an admin page)', 'Log in as ali, open /Admin.'),
  H2('4.2 Student (ali@sqms.local, sara@sqms.local)'),
  ...shot('s01-my-queries', 'My Queries list', 'ali: /Queries.'),
  ...shot('s02-new-query-validation', 'New query form with validation messages', 'ali: /Queries/Create, submit empty.'),
  ...shot('s03-details-submitted', 'Query details while Submitted (Edit and Delete available)', 'ali: /Queries/Details/1.'),
  ...shot('s04-edit-query', 'Edit query (only while Submitted)', 'ali: /Queries/Edit/1.'),
  ...shot('s05-details-conversation', 'Query details with the conversation and follow-up form (the staff internal note on this query is not shown to the student)', 'sara: /Queries/Details/3.'),
  ...shot('s06-resolved-close-reopen', 'Resolved query: close or reopen once', 'sara: /Queries/Details/4.'),
  ...shot('s07-ownership-404', 'Ownership check: another student\'s query returns 404', 'sara: /Queries/Details/1 (ali\'s query). Keep the address bar visible.'),
  ...shot('s08-notifications', 'Notifications page with the unread badge in the menu (bonus)', 'ali: /Notifications after cs.staff clicked Start working on query 2.'),
  H2('4.3 Staff (cs.staff@sqms.local, exam.staff@sqms.local)'),
  ...shot('t01-home-open-count', 'Staff home page with the open-query count', 'cs.staff: / after login.'),
  ...shot('t02-department-queries', 'Department queries with status and priority filters', 'cs.staff: /Staff.'),
  ...shot('t03-department-filtered', 'Department queries filtered by status', 'cs.staff: /Staff?status=1.'),
  ...shot('t04-details-start-reply', 'Query details: Start working button and reply form with internal-note option', 'cs.staff: /Staff/Details/2.'),
  ...shot('t05-internal-note', 'Internal note visible to staff (labelled)', 'exam.staff: /Staff/Details/3.'),
  ...shot('t06-other-department-404', 'Department check: another department\'s query returns 404', 'cs.staff: /Staff/Details/3. Keep the address bar visible.'),
  H2('4.4 Administrator (admin@sqms.local)'),
  ...shot('a01-dashboard', 'Dashboard: queries per status and per department, with charts (bonus)', 'admin: /Admin.'),
  ...shot('a02-users', 'User management', 'admin: /Admin/Users.'),
  ...shot('a03-add-user', 'Add user (role and department)', 'admin: /Admin/CreateUser; optionally pick Staff with no department and submit to show the message.'),
  ...shot('a04-edit-user', 'Edit user (assign staff to a department, activate/deactivate)', 'admin: /Admin/EditUser/<cs.staff id> (click Edit on Ahmed Khan).'),
  ...shot('a05-departments', 'Departments with usage counts (delete blocked while in use)', 'admin: /Admin/Departments.'),
  ...shot('a06-categories', 'Query categories', 'admin: /Admin/Categories.'),
  ...shot('a07-all-queries', 'All queries with filters', 'admin: /Admin/Queries.'),
  ...shot('a08-assign-query', 'Query details: assign / reassign to a department, internal notes visible', 'admin: /Admin/QueryDetails/1 (unassigned) or /3 (has an internal note).'),
];

const problems = [
  H1('5. Problems faced and how we solved them'),
  table(['#', 'Problem', 'Solution'], [
    ['1', 'The newest EF Core / Identity packages (11.x) target .NET 11, but the installed SDK is .NET 10, so the projects did not restore.', 'Targeted net10.0 everywhere and pinned all EF Core, Identity and JwtBearer packages to the latest 10.x version (10.0.15).'],
    ['2', 'SQL Server rejected the first model: Queries and QueryResponses reach AspNetUsers through several cascade paths.', 'Used Restrict (NO ACTION) on every FK to users, departments and categories; only replies cascade with their query. The application blocks deleting anything still in use with a clear message.'],
    ['3', 'Internal notes could reach a student if they were only hidden in the view.', 'QueryService filters them out in the SQL itself (filtered Include) when the caller is a student, so they never reach the controller or view.'],
    ['4', 'A student could try other query ids in the URL (/Queries/Details/7).', 'All query access goes through QueryService.VisibleTo. A query the caller may not see returns 404, the same as a missing id, so ids cannot even be probed. Tested with two students and two departments.'],
    ['5', 'Role and department are stored in the login cookie, so an admin change (deactivate, new department) did not affect a user who was already logged in.', 'AdminService updates the user\'s security stamp and the stamp is validated every minute, so the old cookie stops working. When the admin edits their own account, RefreshSignInAsync re-issues their cookie so they are not logged out.'],
    ['6', 'The admin Users page crashed (HTTP 500): EF Core could not translate OrderBy/Where on a record created through its constructor in the projection.', 'Filter on the entity before the projection, and sort the (small) user list in memory after loading it.'],
    ['7', 'A malformed Activate/Deactivate request (isActive missing or "maybe") silently bound as false and would deactivate the user.', 'Marked the parameter [BindRequired] and check ModelState, returning 400 Bad Request. The same sweep added ModelState checks to all id-only POST actions.'],
    ['8', 'An invalid status value posted to the staff ChangeStatus action bound to the enum default (Submitted).', 'The action checks ModelState first; QueryService also rejects undefined values and every illegal transition.'],
    ['9', 'Disabled form fields are not posted, so locking the admin\'s own role/active fields broke the edit form.', 'The disabled control is only for display; a hidden field posts the value, and AdminService still refuses self-demotion or self-deactivation.'],
    ['10', 'Dropdowns (categories, departments) were empty after a failed POST.', 'Select lists are not posted back, so the controller refills them every time the form is shown again.'],
    ['11', 'The dashboard first assumed "no department" means "Submitted", but an admin can close a query before assigning it.', 'Kept the correct count and removed the misleading link from the "Unassigned" row. Found by comparing the page with the database in tests.'],
    ['12', 'Demo passwords and keys must not be committed as real secrets.', 'Connection string uses Windows authentication; the seed password can be overridden through configuration (user-secrets); the API signing key is stored in user-secrets. The git history was scanned and contains no secrets.'],
    ['13', 'Notifications are usually pushed live with WebSockets (SignalR), which is outside the scope of this project.', 'Store each notification in the database and count the unread ones on every page load (a navbar view component). The badge is up to date after any click or refresh, with plain HTTP only.'],
  ], [450, 4100, 4476]),
];

const testing = [
  H1('6. Testing'),
  P('After each task the application was run and tested with scripted HTTP requests (logging in as different users, posting forms with and without antiforgery tokens, and comparing page results with the database). Test data was removed and the seed data restored after every run. Main results:'),
  table(['Area', 'What was checked', 'Result'], [
    ['Roles', 'Each role opening the other roles\' pages; anonymous users', 'Access Denied / redirected to Login'],
    ['Ownership', 'Student opening, editing, replying to, closing, reopening, deleting another student\'s query', '404 on every route'],
    ['Department', 'Staff opening or changing another department\'s or an unassigned query', '404'],
    ['Lifecycle', 'Full cycle: assign, start, reply, internal note, resolve, reopen, resolve, close', 'Correct status at each step; second reopen refused; nothing allowed after Closed'],
    ['Forged requests', 'Illegal transitions, invalid enum values, fake category/department ids, self-deactivation', 'Rejected with a clear message or 400'],
    ['Antiforgery', 'All 22 POST endpoints without a token; token copied from another user', '400 on all; no data changed'],
    ['Validation', 'Empty, too long, wrong format, mismatched passwords, duplicate e-mail/names', 'Messages shown under the fields'],
    ['Internal notes', 'Student page vs staff/admin page for the same query', 'Never shown to the student'],
    ['Counts', 'Dashboard and staff home counts compared with the database after changes', 'Always equal'],
    ['Notifications', 'Status changed by the admin through the API; badge, list, mark all as read (with and without antiforgery token); query deleted', 'Badge shows 1, then clears; 400 without token; notification removed with its query'],
  ], [1700, 4500, 2826]),
];

const howToRun = [
  H1('7. How to run'),
  ...numbered([
    'Requirements: .NET 10 SDK, SQL Server LocalDB (or SQL Server), and the dotnet-ef tool.',
    ['Check the connection string in ', C('Sqms.Web/appsettings.json'), ' (default: LocalDB, database SqmsDB, Windows authentication).'],
    ['Create the database: ', C('dotnet ef database update --project Sqms.Core --startup-project Sqms.Web')],
    ['Run: ', C('dotnet run --project Sqms.Web'), ' and open http://localhost:5165.'],
    'On first start the seeder creates the roles, accounts, departments, categories and sample queries (section 3.4).',
  ]),
  H2('Solution structure'),
  table(['Project', 'Contents'], [
    ['Sqms.Core', 'Models, enums, ApplicationDbContext, migrations, DbSeeder, services (QueryService, CatalogService, AdminService, NotificationService), CurrentUser, ServiceResult'],
    ['Sqms.Web', 'MVC app: AccountController, QueriesController (student), StaffController, AdminController, HomeController, NotificationsController; ViewModels; Views with a shared role-based _Layout; NotificationBadge view component'],
    ['Sqms.Api', 'Web API for Assignment 4 (reuses Sqms.Core)'],
  ], [1800, 7226]),
];

// ---------- document ----------
const header = new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT,
  border: { bottom: { style: BorderStyle.SINGLE, size: 4, color: 'BFC7D5', space: 4 } },
  children: [new TextRun({ text: 'SQMS: Assignment 3 report', size: 18, color: '777777' })] })] });
const footer = new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER,
  children: [new TextRun({ children: ['Page ', PageNumber.CURRENT, ' of ', PageNumber.TOTAL_PAGES], size: 18, color: '777777' })] })] });
const portrait = { page: { margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 } } };

const doc = new Document({
  creator: authors.map(a => a.name).join(', '),
  title: 'SQMS Assignment 3 report',
  styles: {
    default: { document: { run: { font: FONT, size: 22 } } },
    paragraphStyles: [
      { id: 'Heading1', name: 'Heading 1', basedOn: 'Normal', next: 'Normal', quickFormat: true,
        run: { font: FONT, size: 32, bold: true, color: '1F3A68' }, paragraph: { spacing: { before: 360, after: 160 }, keepNext: true, outlineLevel: 0 } },
      { id: 'Heading2', name: 'Heading 2', basedOn: 'Normal', next: 'Normal', quickFormat: true,
        run: { font: FONT, size: 26, bold: true, color: '2E5597' }, paragraph: { spacing: { before: 240, after: 120 }, keepNext: true, outlineLevel: 1 } },
      { id: 'Heading3', name: 'Heading 3', basedOn: 'Normal', next: 'Normal', quickFormat: true,
        run: { font: FONT, size: 23, bold: true, color: '333333' }, paragraph: { spacing: { before: 200, after: 80 }, keepNext: true, outlineLevel: 2 } },
    ],
  },
  numbering: { config: [
    { reference: 'bullets', levels: [{ level: 0, format: LevelFormat.BULLET, text: '•', alignment: AlignmentType.LEFT,
      style: { paragraph: { indent: { left: 720, hanging: 360 } } } }] },
    { reference: 'numbers', levels: [{ level: 0, format: LevelFormat.DECIMAL, text: '%1.', alignment: AlignmentType.LEFT,
      style: { paragraph: { indent: { left: 720, hanging: 360 } } } }] },
  ] },
  sections: [
    { properties: portrait, children: cover },
    { properties: { ...portrait, type: SectionType.NEXT_PAGE }, headers: { default: header }, footers: { default: footer },
      children: [...problem, ...features, ...database] },
    { properties: { type: SectionType.NEXT_PAGE, page: { size: { orientation: PageOrientation.LANDSCAPE },
        margin: { top: 1000, right: 1000, bottom: 1000, left: 1000 } } },
      headers: { default: header }, footers: { default: footer },
      children: [
        new Paragraph({ alignment: AlignmentType.CENTER, children: [image(path.join(repo, 'docs', 'report', 'er-diagram.png'), 960, 560)] }),
        caption('Figure 1: ER diagram of SqmsDB (generated from the actual database schema)'),
      ] },
    { properties: { ...portrait, type: SectionType.NEXT_PAGE }, headers: { default: header }, footers: { default: footer },
      children: [...tableDescriptions, ...screenshots, ...problems, ...testing, ...howToRun] },
  ],
});

Packer.toBuffer(doc).then(buf => {
  fs.writeFileSync(out, buf);
  console.log('written ' + out);
  console.log('screenshots missing: ' + missingShots.length + (missingShots.length ? ' (' + missingShots.join(', ') + ')' : ''));
});
