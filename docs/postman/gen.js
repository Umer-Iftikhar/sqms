// Generates the "SQMS API" Postman collection (v2.1) and the "SQMS Local" environment.
const fs = require('fs');
const path = require('path');
const out = process.argv[2] || __dirname;

// ---------- test snippets ----------
const status = c => `pm.test("Status code is ${c}", function () { pm.response.to.have.status(${c}); });`;
const time = `pm.test("Response time is below 2000 ms", function () { pm.expect(pm.response.responseTime).to.be.below(2000); });`;
const problem = (c, titlePart) => [
  `pm.test("Body is a JSON ProblemDetails with status ${c}", function () {`,
  `    pm.expect(pm.response.headers.get("Content-Type")).to.include("application/problem+json");`,
  `    pm.expect(pm.response.json().status).to.eql(${c});`,
  `});`,
  ...(titlePart ? [`pm.test("Error title explains the reason", function () { pm.expect(pm.response.json().title).to.include(${JSON.stringify(titlePart)}); });`] : []),
];
const validation = fields => [
  `pm.test("Validation errors name the bad fields", function () {`,
  `    const errors = pm.response.json().errors;`,
  ...fields.map(f => `    pm.expect(errors).to.have.property(${JSON.stringify(f)});`),
  `});`,
];
const noBody = `pm.test("No response body", function () { pm.expect(pm.response.text()).to.eql(""); });`;
const noSecrets = `pm.test("No password data in the response", function () { pm.expect(pm.response.text()).to.not.include("passwordHash"); });`;

// ---------- request builder ----------
function req(name, method, urlPath, token, body, tests, description) {
  const request = {
    method,
    header: body !== undefined ? [{ key: 'Content-Type', value: 'application/json' }] : [],
    url: { raw: `{{baseUrl}}${urlPath}`, host: ['{{baseUrl}}'], path: urlPath.replace(/^\//, '').split('?')[0].split('/') },
    auth: token ? { type: 'bearer', bearer: [{ key: 'token', value: `{{${token}}}`, type: 'string' }] } : { type: 'noauth' },
    description: description || '',
  };
  const q = urlPath.split('?')[1];
  if (q) request.url.query = q.split('&').map(p => { const [key, value] = p.split('='); return { key, value }; });
  if (body !== undefined) request.body = { mode: 'raw', raw: typeof body === 'string' ? body : JSON.stringify(body, null, 2), options: { raw: { language: 'json' } } };
  return { name, event: [{ listen: 'test', script: { type: 'text/javascript', exec: tests } }], request, response: [] };
}
const login = (name, email, saveAs, extra = [], refreshVar) => req(name, 'POST', '/api/auth/login', null,
  { email, password: '{{password}}' },
  [status(200), time,
   `pm.test("Body has an access token, a refresh token and the user", function () {`,
   `    const j = pm.response.json();`,
   `    pm.expect(j.tokenType).to.eql("Bearer");`,
   `    pm.expect(j.accessToken).to.be.a("string").and.not.empty;`,
   `    pm.expect(j.refreshToken).to.be.a("string").and.not.empty;`,
   `    pm.expect(j.user.email).to.eql(${JSON.stringify(email)});`,
   `});`,
   noSecrets, ...extra,
   `pm.environment.set(${JSON.stringify(saveAs)}, pm.response.json().accessToken);`,
   ...(refreshVar ? [`pm.environment.set(${JSON.stringify(refreshVar)}, pm.response.json().refreshToken);`] : [])],
  `Log in as ${email} and save the access token in {{${saveAs}}}.`);

// ---------- folders ----------
const auth = [
  login('Login - admin (200)', 'admin@sqms.local', 'adminToken',
    [`pm.test("Role is Admin", function () { pm.expect(pm.response.json().user.role).to.eql("Admin"); });`], 'adminRefreshToken'),
  login('Login - staff, Computer Science (200)', 'cs.staff@sqms.local', 'staffToken',
    [`pm.test("Role is Staff with a department", function () { const u = pm.response.json().user; pm.expect(u.role).to.eql("Staff"); pm.expect(u.departmentId).to.be.a("number"); });`]),
  login('Login - student ali (200)', 'ali@sqms.local', 'studentToken',
    [`pm.test("Role is Student", function () { pm.expect(pm.response.json().user.role).to.eql("Student"); });`], 'studentRefreshToken'),
  login('Login - student sara (200)', 'sara@sqms.local', 'otherStudentToken',
    [`pm.test("Role is Student", function () { pm.expect(pm.response.json().user.role).to.eql("Student"); });`]),
  req('Login - wrong password (401)', 'POST', '/api/auth/login', null, { email: 'admin@sqms.local', password: 'wrong-password' },
    [status(401), time, ...problem(401, 'Invalid email or password.')],
    'Same message for an unknown e-mail and a wrong password, so e-mails cannot be probed.'),
  req('Login - missing fields (400)', 'POST', '/api/auth/login', null, {},
    [status(400), time, ...validation(['Email', 'Password'])]),
  req('Me - student (200)', 'GET', '/api/auth/me', 'studentToken', undefined,
    [status(200), time,
     `pm.test("Token belongs to ali, role Student", function () { const j = pm.response.json(); pm.expect(j.email).to.eql("ali@sqms.local"); pm.expect(j.role).to.eql("Student"); });`],
    'Shows who the access token belongs to (read from the token claims).'),
  req('Me - no token (401)', 'GET', '/api/auth/me', null, undefined,
    [status(401), time, ...problem(401, 'Unauthorized'),
     `pm.test("WWW-Authenticate is Bearer (no redirect)", function () { pm.expect(pm.response.headers.get("WWW-Authenticate")).to.eql("Bearer"); });`]),
  req('Refresh - student (200)', 'POST', '/api/auth/refresh', null, { refreshToken: '{{studentRefreshToken}}' },
    [status(200), time,
     `pm.test("A NEW refresh token is issued (rotation)", function () {`,
     `    pm.expect(pm.response.json().refreshToken).to.not.eql(pm.environment.get("studentRefreshToken"));`,
     `});`,
     `pm.test("A new access token is issued", function () { pm.expect(pm.response.json().accessToken).to.be.a("string").and.not.empty; });`,
     `// keep the used token to prove reuse is detected, then switch to the new tokens`,
     `pm.environment.set("usedRefreshToken", pm.environment.get("studentRefreshToken"));`,
     `pm.environment.set("studentRefreshToken", pm.response.json().refreshToken);`,
     `pm.environment.set("studentToken", pm.response.json().accessToken);`],
    'Swaps the refresh token for new tokens. The old refresh token is revoked.'),
  req('Refresh - reuse of a used token (401)', 'POST', '/api/auth/refresh', null, { refreshToken: '{{usedRefreshToken}}' },
    [status(401), time, ...problem(401, 'already been used')],
    'Reuse detection: the token was already rotated, so it is refused and the rest of its chain is revoked.'),
  req('Refresh - invalid token (401)', 'POST', '/api/auth/refresh', null, { refreshToken: 'not-a-real-token' },
    [status(401), time, ...problem(401, 'Invalid refresh token.')]),
];

const queries = [
  req('List - admin (200)', 'GET', '/api/queries', 'adminToken', undefined,
    [status(200), time,
     `pm.test("Body is a list of queries", function () { const j = pm.response.json(); pm.expect(j).to.be.an("array").that.is.not.empty; pm.expect(j[0]).to.have.property("id"); pm.expect(j[0]).to.have.property("status"); });`,
     `pm.test("Status is sent as a name", function () { pm.expect(["Submitted","Assigned","InProgress","Resolved","Closed"]).to.include(pm.response.json()[0].status); });`],
    'Admin sees every query.'),
  req('List - staff, own department only (200)', 'GET', '/api/queries', 'staffToken', undefined,
    [status(200), time,
     `pm.test("Every query is in the staff member's department", function () {`,
     `    pm.response.json().forEach(function (q) { pm.expect(q.departmentName).to.eql("Computer Science"); });`,
     `});`,
     `if (pm.response.json().length > 0) { pm.environment.set("staffQueryId", pm.response.json()[0].id); }`]),
  req('Get by id - staff, own department (200)', 'GET', '/api/queries/{{staffQueryId}}', 'staffToken', undefined,
    [status(200), time,
     `pm.test("Query is from the staff member's department", function () { pm.expect(pm.response.json().departmentName).to.eql("Computer Science"); });`,
     `pm.test("Details include the conversation", function () { pm.expect(pm.response.json().responses).to.be.an("array"); });`]),
  req('List - student (403)', 'GET', '/api/queries', 'studentToken', undefined,
    [status(403), time, ...problem(403, 'Forbidden')], 'Students may not list all queries (role check).'),
  req('List - no token (401)', 'GET', '/api/queries', null, undefined,
    [status(401), time, ...problem(401, 'Unauthorized')]),
  req('Status counts - admin (200)', 'GET', '/api/queries/status-counts', 'adminToken', undefined,
    [status(200), time,
     `pm.test("All five statuses are listed", function () {`,
     `    const names = pm.response.json().map(function (r) { return r.status; });`,
     `    pm.expect(names).to.eql(["Submitted","Assigned","InProgress","Resolved","Closed"]);`,
     `});`,
     `pm.test("Every count is a whole number, at least 0", function () { pm.response.json().forEach(function (r) { pm.expect(r.count).to.be.a("number").and.at.least(0); }); });`],
    'Bonus endpoint: number of visible queries per status (admin = all queries).'),
  req('Status counts - no token (401)', 'GET', '/api/queries/status-counts', null, undefined,
    [status(401), time, ...problem(401, 'Unauthorized')]),
  req('Create - student (201)', 'POST', '/api/queries', 'studentToken',
    { title: 'Postman test: transcript request', description: 'Created by the Postman collection run.', categoryId: 1, priority: 'High' },
    [status(201), time,
     `pm.test("New query is Submitted and owned by the caller", function () { const j = pm.response.json(); pm.expect(j.status).to.eql("Submitted"); pm.expect(j.studentName).to.eql("Ali Raza"); pm.expect(j.priority).to.eql("High"); });`,
     `pm.test("Location header points to the new query", function () { pm.expect(pm.response.headers.get("Location")).to.include("/api/queries/" + pm.response.json().id); });`,
     `// save the new id for the following requests`,
     `pm.environment.set("queryId", pm.response.json().id);`],
    'Creates a query and saves its id in {{queryId}}. Status, owner and date are set by the server.'),
  req('Create - invalid body (400)', 'POST', '/api/queries', 'studentToken', { title: '', priority: 'Low' },
    [status(400), time, ...validation(['Title', 'Description', 'CategoryId'])],
    'Empty title, no description, no category: each field gets its own message.'),
  req('Create - staff (403)', 'POST', '/api/queries', 'staffToken',
    { title: 'x', description: 'x', categoryId: 1, priority: 'Low' },
    [status(403), time, ...problem(403, 'Forbidden')], 'Only students submit queries.'),
  req('Get by id - owner (200)', 'GET', '/api/queries/{{queryId}}', 'studentToken', undefined,
    [status(200), time,
     `pm.test("It is the query just created", function () { pm.expect(pm.response.json().id).to.eql(Number(pm.environment.get("queryId"))); });`,
     `pm.test("Category name is included", function () { pm.expect(pm.response.json().categoryName).to.be.a("string").and.not.empty; });`, noSecrets]),
  req("Get by id - another student's query (404)", 'GET', '/api/queries/{{queryId}}', 'otherStudentToken', undefined,
    [status(404), time, ...problem(404, 'Query not found.')],
    "Ownership: someone else's query is 404 (not 403), so ids cannot be probed."),
  req('Get by id - missing id (404)', 'GET', '/api/queries/999999', 'adminToken', undefined,
    [status(404), time, ...problem(404, 'Query not found.')]),
  req('Add response - owner (201)', 'POST', '/api/queries/{{queryId}}/responses', 'studentToken',
    { message: 'Adding my roll number: 09-131242-000.' },
    [status(201), time,
     `pm.test("Reply is stored as the student's, not as a note", function () { const j = pm.response.json(); pm.expect(j.isFromStudent).to.be.true; pm.expect(j.isInternalNote).to.be.false; pm.expect(j.responderName).to.eql("Ali Raza"); });`]),
  req('Add response - internal note by student (400)', 'POST', '/api/queries/{{queryId}}/responses', 'studentToken',
    { message: 'x', isInternalNote: true },
    [status(400), time, ...problem(400, 'Only staff can add internal notes.')]),
  req('Add response - admin (403)', 'POST', '/api/queries/{{queryId}}/responses', 'adminToken', { message: 'x' },
    [status(403), time, ...problem(403, 'Forbidden')], 'Only the owner student and department staff reply.'),
  req("Add response - another student's query (404)", 'POST', '/api/queries/{{queryId}}/responses', 'otherStudentToken', { message: 'x' },
    [status(404), time, ...problem(404, 'Query not found.')]),
  req('Update status - student (403)', 'PUT', '/api/queries/{{queryId}}/status', 'studentToken', { status: 'Closed' },
    [status(403), time, ...problem(403, 'Forbidden')]),
  req('Update status - unknown value (400)', 'PUT', '/api/queries/{{queryId}}/status', 'adminToken', { status: 'Done' },
    [status(400), time,
     `pm.test("Body is a validation problem", function () { pm.expect(pm.response.json().errors).to.be.an("object"); });`]),
  req('Update status - illegal transition (400)', 'PUT', '/api/queries/{{queryId}}/status', 'adminToken', { status: 'InProgress' },
    [status(400), time, ...problem(400, 'Submitted -> InProgress')],
    'Submitted -> InProgress is not a legal move (a department must be assigned first).'),
  req('Update status - staff, not their department (404)', 'PUT', '/api/queries/{{queryId}}/status', 'staffToken', { status: 'InProgress' },
    [status(404), time, ...problem(404, 'Query not found.')]),
  req('Update status - admin closes (204)', 'PUT', '/api/queries/{{queryId}}/status', 'adminToken', { status: 'Closed' },
    [status(204), time, noBody], 'Admin may close any open query.'),
  req('Get by id - after closing (200)', 'GET', '/api/queries/{{queryId}}', 'adminToken', undefined,
    [status(200), time,
     `pm.test("Status is now Closed", function () { pm.expect(pm.response.json().status).to.eql("Closed"); });`,
     `pm.test("The student's reply is in the conversation", function () { pm.expect(pm.response.json().responses).to.have.lengthOf(1); });`]),
  req('Add response - on a Closed query (400)', 'POST', '/api/queries/{{queryId}}/responses', 'studentToken', { message: 'one more thing' },
    [status(400), time, ...problem(400, 'Replies are not allowed on a Closed query.')]),
  req('Delete - student (403)', 'DELETE', '/api/queries/{{queryId}}', 'studentToken', undefined,
    [status(403), time, ...problem(403, 'Forbidden')]),
  req('Delete - admin (204)', 'DELETE', '/api/queries/{{queryId}}', 'adminToken', undefined,
    [status(204), time, noBody], 'Removes the test query (its replies are deleted with it).'),
  req('Get by id - after delete (404)', 'GET', '/api/queries/{{queryId}}', 'adminToken', undefined,
    [status(404), time, ...problem(404, 'Query not found.')]),
  req('Delete - already deleted (404)', 'DELETE', '/api/queries/{{queryId}}', 'adminToken', undefined,
    [status(404), time, ...problem(404, 'Query not found.')]),
];

const logout = [
  req('Logout - admin (204)', 'POST', '/api/auth/logout', 'adminToken', { refreshToken: '{{adminRefreshToken}}' },
    [status(204), time, noBody], 'Revokes the refresh token. The access token expires on its own (15 min).'),
  req('Refresh - after logout (401)', 'POST', '/api/auth/refresh', null, { refreshToken: '{{adminRefreshToken}}' },
    [status(401), time, ...problem(401, 'has been revoked')]),
  req('Logout - no token (401)', 'POST', '/api/auth/logout', null, { refreshToken: '{{adminRefreshToken}}' },
    [status(401), time, ...problem(401, 'Unauthorized')]),
];

const collection = {
  info: {
    name: 'SQMS API',
    description: 'Student Query Management System, Assignment 4 Web API. Run the whole collection in order with the "SQMS Local" environment: ' +
      'the Auth folder logs in as each role and saves the tokens; the Queries folder creates its own test query (id saved in {{queryId}}), ' +
      'exercises every endpoint with success and failure cases, and deletes the query at the end, so the run can be repeated. ' +
      'Start the API first: dotnet run --project Sqms.Api (http://localhost:5253).',
    schema: 'https://schema.getpostman.com/json/collection/v2.1.0/collection.json',
  },
  item: [
    { name: '1. Auth', item: auth },
    { name: '2. Queries', item: queries },
    { name: '3. Logout', item: logout },
  ],
};

const environment = {
  name: 'SQMS Local',
  values: [
    { key: 'baseUrl', value: 'http://localhost:5253', type: 'default', enabled: true },
    { key: 'password', value: 'Pass@123', type: 'default', enabled: true },
    ...['adminToken', 'adminRefreshToken', 'staffToken', 'studentToken', 'studentRefreshToken', 'otherStudentToken',
        'usedRefreshToken', 'queryId', 'staffQueryId'].map(k => ({ key: k, value: '', type: 'default', enabled: true })),
  ],
};

fs.writeFileSync(path.join(out, 'SQMS-API.postman_collection.json'), JSON.stringify(collection, null, 2));
fs.writeFileSync(path.join(out, 'SQMS-Local.postman_environment.json'), JSON.stringify(environment, null, 2));
const reqs = [auth, queries, logout].flat();
const testCounts = reqs.map(r => r.event[0].script.exec.filter(l => l.startsWith('pm.test(')).length);
console.log(`requests: ${reqs.length}, tests: ${testCounts.reduce((a, b) => a + b, 0)}, min tests per request: ${Math.min(...testCounts)}`);
