// Builds the Assignment 4 (Web API) report for SQMS as a .docx.
// Usage: node build-api-report.js <repoRoot> <outFile>
// Request list: docs/postman/SQMS-API.postman_collection.json. Actual results: docs/postman/results/newman-run.json.
// Screenshots: docs/report/screenshots-api/<name>.png when present, otherwise a SCREENSHOT PENDING box.
// Helpers and styles are the same as build-report.js (Assignment 3).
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
let figNo = 0;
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

// ---------- API report data ----------
const apiShotDir = path.join(repo, 'docs', 'report', 'screenshots-api');
function apiShot(name, title, what) {
  // Same as shot(), but reads from screenshots-api/.
  const file = path.join(apiShotDir, name + '.png');
  const cap = `Figure ${++figNo}: ${title}`;
  if (fs.existsSync(file)) {
    return [new Paragraph({ alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120 }, children: [image(file, 600, 380)] }), caption(cap)];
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

// The requests, in collection order, from the exported collection.
const collection = JSON.parse(fs.readFileSync(path.join(repo, 'docs', 'postman', 'SQMS-API.postman_collection.json'), 'utf8'));
const requests = [];
(function walk(items, folder) {
  for (const it of items) {
    if (it.item) { walk(it.item, it.name); continue; }
    const tests = (it.event || []).filter(e => e.listen === 'test')
      .flatMap(e => e.script.exec).filter(l => l.startsWith('pm.test(')).length;
    const urlPath = '/' + it.request.url.path.join('/');
    requests.push({ folder, name: it.name, method: it.request.method, url: urlPath,
      expected: (it.name.match(/\((\d{3})\)\s*$/) || [])[1] || '', tests });
  }
})(collection.item, '');
const pad = n => String(n).padStart(2, '0');

// Actual results from the Newman run export (docs/postman/results/newman-run.json).
const runFile = path.join(repo, 'docs', 'postman', 'results', 'newman-run.json');
const run = fs.existsSync(runFile) ? JSON.parse(fs.readFileSync(runFile, 'utf8')).run : null;
const actual = run ? run.executions.map(e => ({
  code: e.response.code, passed: (e.assertions || []).filter(a => !a.error).length, total: (e.assertions || []).length,
  url: '/' + e.request.url.path.join('/'),
})) : [];

// ---------- content ----------
const cover = [
  new Paragraph({ spacing: { before: 2400, after: 120 }, alignment: AlignmentType.CENTER,
    children: [new TextRun({ text: 'Visual Programming (CSC 313)', size: 28, color: '555555' })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 120 },
    children: [new TextRun({ text: 'Assignment No. 4', size: 32, bold: true, color: '1F3A68' })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 240 },
    children: [new TextRun({ text: 'Student Query Management System (SQMS)', size: 48, bold: true, font: FONT })] }),
  new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 1200 },
    children: [new TextRun({ text: 'Part 2: Web API and Postman Testing', size: 30, color: '333333' })] }),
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
    children: [new TextRun({ text: 'Technology: ASP.NET Core Web API (.NET 10), Entity Framework Core 10, SQL Server, JWT, Postman', size: 20, color: '555555' })] }),
  pageBreak(),
  new Paragraph({ spacing: { after: 160 }, children: [new TextRun({ text: 'Contents', size: 32, bold: true, color: '1F3A68' })] }),
  new TableOfContents('Contents', { hyperlink: true, headingStyleRange: '1-2' }),
  pageBreak(),
];

const overview = [
  H1('1. Overview'),
  P('Assignment No. 3 built the MVC web pages of the Student Query Management System. Other applications, such as a mobile app or a student portal, now need the same query data. This assignment adds a RESTful Web API to the SQMS solution and proves with Postman that every endpoint uses the right HTTP verb, returns the right status code and enforces the same rules as the web pages.'),
  H2('1.1 Where the API lives'),
  table(['Project', 'Role'], [
    ['Sqms.Core', 'Shared by both applications: models, ApplicationDbContext, migrations, seeder and the services. QueryService holds every query rule (visibility, ownership, status transitions, internal notes).'],
    ['Sqms.Web', 'The MVC application from Assignment No. 3 (cookie authentication).'],
    ['Sqms.Api', 'The Web API: Controllers (AuthController, QueriesController), Dtos, and Auth (TokenService, RefreshTokenService, JwtSettings).'],
  ], [1800, 7226]),
  spacer(),
  P(['The brief suggests an ', I('Api'), ' folder inside the MVC project. We put the API controllers in a separate project, ', B('Sqms.Api'), ', that references Sqms.Core. Both projects get the ', B('same ApplicationDbContext through dependency injection'), ' (registered with AddDbContext in each Program.cs) and use the same SqmsDB database and the same QueryService. Keeping them apart means the API has only JWT authentication and the web pages only cookie authentication, so neither can affect the other, and a fix to a rule in QueryService is used by both automatically.']),
];

const endpoints = [
  H1('2. API endpoints implemented'),
  P('All endpoints are under /api, return JSON, and are marked with [ApiController]. Every error response is a ProblemDetails JSON body (status, title, detail), so a client can always read why a request failed.'),
  H2('2.1 Endpoints from the brief'),
  table(['Endpoint', 'Verb', 'Who can use it', 'Success', 'Failure cases'], [
    ['/api/auth/login', 'POST', 'Anyone', '200 OK', '400 (missing fields), 401 (wrong e-mail/password or deactivated)'],
    ['/api/queries', 'GET', 'Staff, Admin', '200 OK', '401 (no token), 403 (student)'],
    ['/api/queries/{id}', 'GET', 'Owner, Staff (own department), Admin', '200 OK', '401, 404 (missing or not yours)'],
    ['/api/queries', 'POST', 'Student', '201 Created', '400 (invalid body), 401, 403 (staff/admin)'],
    ['/api/queries/{id}/status', 'PUT', 'Staff (own department), Admin', '204 No Content', '400 (unknown status or illegal transition), 401, 403 (student), 404'],
    ['/api/queries/{id}/responses', 'POST', 'Owner, Staff (own department)', '201 Created', '400 (Closed query, internal note by a student), 401, 403 (admin), 404'],
    ['/api/queries/{id}', 'DELETE', 'Admin', '204 No Content', '401, 403 (student/staff), 404'],
  ], [2300, 800, 2100, 1300, 2526]),
  spacer(),
  H2('2.2 Extra endpoints'),
  table(['Endpoint', 'Verb', 'Who', 'Success', 'Purpose'], [
    ['/api/auth/refresh', 'POST', 'Anyone with a refresh token', '200 OK', 'Swap a refresh token for a new access token and a new refresh token (rotation). 401 if unknown, expired or already used.'],
    ['/api/auth/logout', 'POST', 'Logged-in user', '204 No Content', 'Revoke the caller\'s refresh token. 401 without an access token.'],
    ['/api/auth/me', 'GET', 'Logged-in user', '200 OK', 'Show who the access token belongs to (read from its claims).'],
    ['/api/queries/status-counts', 'GET', 'Logged-in user', '200 OK', 'Bonus: number of queries per status, counting only the queries the caller may see.'],
  ], [2300, 800, 1800, 1300, 2826]),
  spacer(),
  H2('2.3 Request and response shapes (DTOs)'),
  P('Controllers never accept or return database entities. The DTO classes in Sqms.Api/Dtos decide exactly which fields travel over the wire:'),
  table(['DTO', 'Used by', 'Fields'], [
    ['CreateQueryRequest', 'POST /api/queries', 'Title (required, max 200), Description (required, max 4000), CategoryId (required, ≥ 1), Priority (Low/Medium/High)'],
    ['UpdateStatusRequest', 'PUT /api/queries/{id}/status', 'Status: one of Submitted, Assigned, InProgress, Resolved, Closed'],
    ['CreateResponseRequest', 'POST /api/queries/{id}/responses', 'Message (required), IsInternalNote (staff only)'],
    ['QueryListItemDto', 'GET /api/queries', 'Id, Title, Status, Priority, CreatedOn, WasReopened, StudentName, CategoryName, DepartmentId/Name, AssignedStaffName'],
    ['QueryDetailsDto', 'GET /api/queries/{id}, POST /api/queries', 'All of the above plus Description, ids, and Responses (internal notes removed for students)'],
    ['ResponseDto', 'POST /api/queries/{id}/responses, inside QueryDetailsDto', 'Id, Message, IsInternalNote, CreatedOn, ResponderId, ResponderName, IsFromStudent'],
    ['StatusCountDto', 'GET /api/queries/status-counts', 'Status, Count'],
  ], [2300, 2700, 4026]),
  spacer(),
  P('Status and priority travel as names ("InProgress", "High") instead of numbers, so responses are readable in Postman. No DTO contains a password hash.'),
];

const auth = [
  H1('3. Authentication and authorization'),
  P(['The brief describes signing in to the API with the same cookie as the MVC part. We used its bonus option instead: ', B('token-based login with JWT'), '. A mobile app or another server cannot easily keep a browser cookie, but it can send a token in the Authorization header. The API has no cookie authentication at all.']),
  H2('3.1 How a client logs in'),
  ...numbered([
    ['POST /api/auth/login with e-mail and password. ASP.NET Core Identity checks the password against the salted hash; a deactivated user is refused.'],
    ['The answer contains an ', B('access token'), ' (a JWT signed with HMAC-SHA256, valid 15 minutes, holding the user id, name, e-mail, role and department) and a ', B('refresh token'), ' (a random value valid 7 days).'],
    ['The client sends ', C('Authorization: Bearer <access token>'), ' with every request. [Authorize(Roles = ...)] reads the role from the token.'],
    ['When the access token expires, the client calls POST /api/auth/refresh with the refresh token and gets a new pair, without sending the password again.'],
    'POST /api/auth/logout revokes the refresh token, so it cannot be used again.',
  ]),
  H2('3.2 Refresh token rotation and reuse detection'),
  ...bullets([
    'Only the SHA-256 hash of a refresh token is stored (RefreshTokens table), so a copy of the database does not reveal usable tokens.',
    'Every refresh revokes the token that was used and issues a new one linked to it (ReplacedByTokenHash). A refresh token therefore works only once.',
    'If an already-used token comes back, someone may have copied it: the API refuses it and revokes every newer token in the same chain, so that session must log in again. Postman request 10 tests exactly this.',
    'Two refreshes with the same token at the same moment cannot both succeed: the old token is revoked with one conditional UPDATE ("... WHERE RevokedOn IS NULL"), which SQL Server runs atomically.',
    'Role and department are read from the database again on every refresh, so a change made by the admin is in the next access token.',
  ]),
  H2('3.3 401 and 403 for /api paths'),
  P('The brief asks for 401/403 instead of a redirect to the login page. Because the API uses JWT and no cookies, there is no login page to redirect to. The JwtBearer events are customised so that:'),
  ...bullets([
    [B('401 Unauthorized'), ' (no token, invalid or expired token) returns a ProblemDetails body that says which of these happened, with the header WWW-Authenticate: Bearer.'],
    [B('403 Forbidden'), ' (valid token, role not allowed) returns a ProblemDetails body "Your role is not allowed to use this endpoint."'],
    'Unknown routes, wrong HTTP methods and unhandled exceptions also return ProblemDetails JSON, never an HTML page.',
  ]),
  H2('3.4 Secrets'),
  P(['The signing key is stored with user-secrets (', C('dotnet user-secrets set "Jwt:Key" "<32+ characters>" --project Sqms.Api'), '). appsettings.json holds only a sample value, and the API refuses to start if it is still using that sample key, so it can never run with a key that is public in the source code.']),
  H2('3.5 RefreshTokens table'),
  table(['Column', 'Type', 'Null', 'Key / notes'], [
    ['Id', 'int', 'No', 'PK, identity'],
    ['UserId', 'nvarchar(450)', 'No', 'FK → AspNetUsers.Id; on delete Cascade'],
    ['TokenHash', 'nvarchar(64)', 'No', 'SHA-256 of the token (hex); unique index'],
    ['CreatedOn / ExpiresOn', 'datetime2', 'No', 'UTC; 7 days after creation'],
    ['RevokedOn', 'datetime2', 'Yes', 'Set by rotation or logout'],
    ['ReplacedByTokenHash', 'nvarchar(64)', 'Yes', 'The token that replaced this one (used for reuse detection)'],
  ], [2300, 1700, 800, 4226]),
  spacer(),
];

const requirements = [
  H1('4. How the API meets the requirements'),
  table(['Requirement (brief section 5)', 'Implementation'], [
    ['[ApiController] and routes starting with api/', 'AuthController: [Route("api/auth")], QueriesController: [Route("api/queries")], both [ApiController].'],
    ['Return DTOs, not entities; no password hashes', 'All input and output types are DTO classes (section 2.3). Every login test checks that the response does not contain "passwordHash".'],
    ['Never show internal notes to a student', 'QueryService removes them in the SQL query itself (filtered Include) when the caller is a student. A student also cannot create one (400).'],
    ['Return results with the matching helper methods', 'Success: Ok, CreatedAtAction (POST query and POST response, with a Location header) and NoContent. Errors: BadRequest (400), Unauthorized (401, login and refresh), Forbid (403) and NotFound (404). BadRequest, Unauthorized and NotFound are given a ProblemDetails body whose title explains the reason; Forbid, and the 401/403 for a missing token or wrong role, are answered by the JWT handler events with the same kind of JSON body (section 3.3).'],
    ['Login and authorization for later requests', 'JWT bearer tokens instead of a cookie (bonus option, section 3). Postman saves the token from the login request in an environment variable and sends it with each later request.'],
    ['/api paths return 401/403, never a redirect', 'No cookies in the API; JwtBearer events return JSON 401/403 (section 3.3).'],
    ['ModelState.IsValid in every POST and PUT', '[ApiController] checks ModelState before every action and returns 400 with the field errors automatically. Data annotations on every request DTO.'],
    ['Only the five query statuses in the status endpoint', 'UpdateStatusRequest uses [EnumDataType]; an unknown name ("Done") or number is rejected with 400. QueryService checks it again and also rejects illegal transitions with 400.'],
    ['Ownership: students only their own queries, staff only their department', 'Every read and write goes through QueryService.VisibleTo. A query the caller may not see returns 404, exactly like a missing id, so ids cannot be probed.'],
    ['Same ApplicationDbContext through DI', 'builder.Services.AddDbContext<ApplicationDbContext>() in Sqms.Api/Program.cs; QueryService receives it through its constructor.'],
  ], [3000, 6026]),
  spacer(),
];

const postman = [
  H1('5. Postman testing'),
  H2('5.1 Collection and environment'),
  P(['The collection ', B('SQMS API'), ' (docs/postman/SQMS-API.postman_collection.json) has ', B(String(requests.length) + ' requests'), ' in three folders that run in order: 1. Auth, 2. Queries, 3. Logout. The environment ', B('SQMS Local'), ' (docs/postman/SQMS-Local.postman_environment.json) holds the variables below. Both files are exported in Postman v2.1 JSON format.']),
  table(['Variable', 'Set by', 'Used for'], [
    ['baseUrl', 'Fixed: http://localhost:5253', 'Every request URL'],
    ['password', 'Fixed: the demo password', 'The login requests'],
    ['adminToken, staffToken, studentToken, otherStudentToken', 'Test scripts of the four login requests', 'Authorization: Bearer header for each role (student ali and student sara)'],
    ['adminRefreshToken, studentRefreshToken, usedRefreshToken', 'Login and refresh test scripts', 'Refresh, reuse-detection and logout requests'],
    ['queryId', 'Test script of "Create - student (201)"', 'Every later request on the new query'],
    ['staffQueryId', 'Test script of "List - staff, own department only"', 'Get by id as staff'],
  ], [3200, 2900, 2926]),
  spacer(),
  H2('5.2 Test scripts'),
  P(['Every request has at least three pm.test checks: ', B('the status code'), ', ', B('the response time'), ' (below 2000 ms), and at least one ', B('check on the body'), '. In total the collection has ' + requests.reduce((a, r) => a + r.tests, 0) + ' tests. Examples of body checks:']),
  ...bullets([
    'Success responses: the token type is Bearer and both tokens are present; the new query is Submitted and owned by the caller; every query returned to staff belongs to their department; the Location header points at the new query.',
    'Error responses: the body is application/problem+json with the expected status, and the title explains the reason (for example "already been used" for a reused refresh token).',
    'Validation errors: the errors object names each wrong field (Title, Description, CategoryId).',
    'Security: no response contains "passwordHash"; a deleted query really returns 404 afterwards.',
  ]),
  H2('5.3 Success and failure cases per endpoint'),
  table(['Endpoint', 'Success case(s)', 'Failure case(s)'], [
    ['POST /api/auth/login', '4 (admin, staff, two students)', 'wrong password (401), missing fields (400)'],
    ['GET /api/queries', 'admin (200), staff (200)', 'student (403), no token (401)'],
    ['GET /api/queries/{id}', 'staff (200), owner (200), after closing (200)', 'another student (404), missing id (404), after delete (404)'],
    ['POST /api/queries', 'student (201)', 'invalid body (400), staff (403)'],
    ['PUT /api/queries/{id}/status', 'admin closes (204)', 'student (403), unknown value (400), illegal transition (400), staff of another department (404)'],
    ['POST /api/queries/{id}/responses', 'owner (201)', 'internal note by student (400), admin (403), another student (404), Closed query (400)'],
    ['DELETE /api/queries/{id}', 'admin (204)', 'student (403), already deleted (404)'],
    ['POST /api/auth/refresh', 'student (200)', 'reused token (401), invalid token (401), after logout (401)'],
    ['POST /api/auth/logout', 'admin (204)', 'no token (401)'],
    ['GET /api/auth/me', 'student (200)', 'no token (401)'],
    ['GET /api/queries/status-counts', 'admin (200)', 'no token (401)'],
  ], [2800, 2800, 3426]),
  spacer(),
  P('The collection creates its own query and deletes it at the end, so it can be run again and again without changing the seeded data.'),
];

const runner = [
  H1('6. Collection Runner result'),
  P('The whole collection was run with the Postman Collection Runner (environment SQMS Local, one iteration, in collection order).'),
  ...apiShot('runner', 'Postman Collection Runner: all requests and tests passed', 'Postman: SQMS API collection > Run > Run SQMS API; capture the summary with the pass/fail counts.'),
  P(['The same collection was also run from the command line with Newman, Postman\'s collection runner for the terminal (', C('newman run SQMS-API.postman_collection.json -e SQMS-Local.postman_environment.json'), '):']),
  ...(fs.existsSync(path.join(repo, 'docs', 'postman', 'results', 'newman-results.png'))
    ? [new Paragraph({ alignment: AlignmentType.CENTER, keepNext: true, spacing: { before: 120 },
        children: [image(path.join(repo, 'docs', 'postman', 'results', 'newman-results.png'), 560, 760)] }),
       caption(`Figure ${++figNo}: Newman run of the same collection: ${run ? run.stats.requests.total + ' requests, ' + run.stats.assertions.total + ' tests, ' + run.stats.assertions.failed + ' failed' : ''}`)]
    : []),
];

const shots = [
  H1('7. Screenshots of every request'),
  P('Each screenshot shows the request (verb, URL, body) in Postman with its response status and the Test Results tab.'),
  ...requests.flatMap((r, i) => apiShot(`pm-${pad(i + 1)}`, `${pad(i + 1)}. ${r.method} ${r.url}: ${r.name}`,
    `Postman: send "${r.name}" and capture the response with the Test Results tab.`)),
];

const results = [
  H1('8. Results table'),
  P(run
    ? `One row per request, in the order the collection runs. Actual codes are from the test run (${run.stats.requests.total} requests, ${run.stats.assertions.total} tests, ${run.stats.assertions.failed} failed).`
    : 'One row per request, in the order the collection runs.'),
  table(['#', 'Request', 'Verb', 'URL', 'Expected', 'Actual', 'Pass/Fail'],
    requests.map((r, i) => {
      const a = actual[i];
      const pass = a && String(a.code) === r.expected && a.passed === a.total;
      return [pad(i + 1), r.name.replace(/\s*\(\d{3}\)\s*$/, ''), r.method, a ? a.url : r.url, r.expected,
        a ? String(a.code) : '', a ? (pass ? 'Pass' : 'Fail') : ''];
    }), [450, 2700, 850, 2350, 900, 800, 976]),
  spacer(),
];

const bonus = [
  H1('9. Bonus features'),
  table(['Bonus (brief section 9)', 'What was done'], [
    ['Token-based login with JWT instead of cookies', 'Access tokens (15 minutes) plus refresh tokens (7 days) with rotation, reuse detection and logout (section 3).'],
    ['Swagger documentation for the API', '.NET 10 generates the OpenAPI document at /openapi/v1.json; Swagger UI at /swagger shows every endpoint and has an Authorize button where the access token is pasted once (Figure below). Only in Development.'],
    ['Extra endpoint: number of queries per status', 'GET /api/queries/status-counts returns all five statuses with their counts, limited to the queries the caller may see (student: own, staff: department, admin: all).'],
    ['Postman script that saves the new query id', 'The test script of "Create - student (201)" runs pm.environment.set("queryId", pm.response.json().id); the next 18 requests use {{queryId}}. The login scripts save the tokens the same way.'],
  ], [3000, 6026]),
  spacer(),
  ...apiShot('swagger', 'Swagger UI at http://localhost:5253/swagger', 'Open /swagger while the API runs.'),
  P('The in-app notifications added to the MVC part (Assignment No. 3 bonus) are created inside QueryService, so a status change made through this API also notifies the student in the web application.'),
];

const problems = [
  H1('10. Problems faced and how we solved them'),
  table(['#', 'Problem', 'Solution'], [
    ['1', 'Microsoft.AspNetCore.Authentication.JwtBearer installed as version 11.0.0, which targets .NET 11 and does not work with our .NET 10 projects.', 'Pinned it to 10.0.15, the same version line as the EF Core and Identity packages.'],
    ['2', 'By default JwtBearer renames the claims in a token ("role" becomes a long Microsoft URI), so [Authorize(Roles = ...)] would not find the role.', 'Set MapInboundClaims = false and RoleClaimType = "role", so the claim names stay exactly as written in the token.'],
    ['3', 'The default 401 and 403 answers have an empty body, so a client (and our Postman tests) could not tell why a request failed.', 'Handled the JwtBearer OnChallenge and OnForbidden events to write a ProblemDetails JSON body; added AddProblemDetails, UseExceptionHandler and UseStatusCodePages so every other error is JSON too.'],
    ['4', 'JWT validation allows 5 minutes of clock skew by default, so a 15-minute token would really work for about 20 minutes.', 'Reduced ClockSkew to 30 seconds.'],
    ['5', 'A body with an unknown status ("status": "Done") returned an error message containing .NET type names.', 'Enums are read and written as names (JsonStringEnumConverter) and AllowInputFormatterExceptionMessages = false: the client still gets 400 with the field name, without internal details.'],
    ['6', 'A stolen refresh token could be used for 7 days.', 'Rotation: each refresh token works once. Reuse of an old token revokes the whole chain. A conditional UPDATE makes two simultaneous refreshes with the same token impossible.'],
    ['7', 'The JWT signing key must not be in the source code, but the API needs it to start.', 'The key is in user-secrets. appsettings.json has a sample value and the API refuses to start with it, with a clear message.'],
    ['8', 'The .NET 10 API template no longer includes Swagger; it only produces an OpenAPI document.', 'Added only the Swashbuckle.AspNetCore.SwaggerUI package and pointed it at the built-in document. A document transformer adds the Bearer security scheme so the Authorize button works.'],
    ['9', 'The new route /api/queries/status-counts could be confused with /api/queries/{id}.', 'The id route uses the {id:int} constraint, so "status-counts" never matches it.'],
    ['10', 'Running the collection twice used to need fresh data.', 'The collection creates its own query, saves its id, and deletes it at the end; tokens are saved by the login scripts. The run is repeatable.'],
  ], [450, 4100, 4476]),
];

const howToRun = [
  H1('11. How to run'),
  ...numbered([
    ['Create the database (if not done for Assignment 3): ', C('dotnet ef database update --project Sqms.Core --startup-project Sqms.Web')],
    ['Set a signing key once: ', C('dotnet user-secrets set "Jwt:Key" "<at least 32 characters>" --project Sqms.Api')],
    ['Run the API: ', C('dotnet run --project Sqms.Api'), ' (http://localhost:5253; Swagger UI at /swagger).'],
    'In Postman, import docs/postman/SQMS-API.postman_collection.json and docs/postman/SQMS-Local.postman_environment.json, select the SQMS Local environment, and run the collection.',
  ]),
  P('Seeded accounts (password Pass@123): admin@sqms.local, cs.staff@sqms.local (Computer Science), exam.staff@sqms.local (Examinations), ali@sqms.local and sara@sqms.local (students).'),
];

// ---------- document ----------
const header = new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT,
  border: { bottom: { style: BorderStyle.SINGLE, size: 4, color: 'BFC7D5', space: 4 } },
  children: [new TextRun({ text: 'SQMS: Assignment 4 report', size: 18, color: '777777' })] })] });
const footer = new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER,
  children: [new TextRun({ children: ['Page ', PageNumber.CURRENT, ' of ', PageNumber.TOTAL_PAGES], size: 18, color: '777777' })] })] });
const portrait = { page: { margin: { top: 1440, right: 1440, bottom: 1440, left: 1440 } } };

const doc = new Document({
  creator: authors.map(a => a.name).join(', '),
  title: 'SQMS Assignment 4 report',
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
      children: [...overview, ...endpoints, ...auth, ...requirements, ...postman, ...runner, ...shots, ...results, ...bonus, ...problems, ...howToRun] },
  ],
});

Packer.toBuffer(doc).then(buf => {
  fs.writeFileSync(out, buf);
  console.log('written ' + out);
  console.log('screenshots missing: ' + missingShots.length + (missingShots.length ? ' (' + missingShots.join(', ') + ')' : ''));
});
