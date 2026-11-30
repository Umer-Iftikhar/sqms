# SQMS specification

## 1. Roles
Student: registers, submits/tracks queries, replies, closes/reopens.
Staff: one department, works that department's queries.
Admin: manages users/departments/categories, assigns queries, sees reports.

## 2. Lifecycle and transitions
Submitted -> Assigned -> InProgress -> Resolved -> Closed
- Admin: assigns/reassigns department (Submitted -> Assigned); can close any query.
- Staff: Assigned -> InProgress, InProgress -> Resolved. Cannot set Submitted/Closed.
- Student: Resolved -> Closed; Resolved -> InProgress ("reopen", once only,
  WasReopened = true).
- Student edit/delete only while Submitted. Follow-up replies only while not Closed.
- Draft assumption: reassigning to another department clears AssignedStaffId and
  sets status Assigned.
Priority: Low, Medium, High.

## 3. MVC requirements (Assignment 3)
Auth: student-only registration, login by email, Identity hashing, seeded admin,
role-based [Authorize], inactive users blocked.
Student: create query (title, category, description, priority); my-queries list
(status, date, department); details with conversation; follow-up; reopen/close;
edit/delete while Submitted.
Staff: department list with status/priority filters; open query, reply, change
status; internal notes (hidden from students); open-query count on home.
Admin: users (add/edit/deactivate, assign staff to department); departments and
categories CRUD (block delete if used); all queries + assign/reassign; dashboard
counts per status and per department.
Validation: data annotations on every ViewModel, messages shown in views,
ModelState on every POST, antiforgery on all form posts.
Security: ownership check (student: own queries; staff: own department only).
UI: Bootstrap, consistent layout, role-based menu.

## 4. API requirements (Assignment 4)
Auth: POST /api/auth/login (200 | 401), POST /api/auth/refresh, POST /api/auth/logout
(the last two are extras for rotation).
| Endpoint                    | Verb   | Roles               | Success | Failures      |
| /api/queries                | GET    | Staff, Admin        | 200     | 401, 403      |
| /api/queries/{id}           | GET    | Owner, Staff*, Admin| 200     | 404           |
| /api/queries                | POST   | Student             | 201     | 400           |
| /api/queries/{id}/status    | PUT    | Staff*, Admin       | 204     | 400, 404      |
| /api/queries/{id}/responses | POST   | Owner, Staff*       | 201     | 400, 404      |
| /api/queries/{id}           | DELETE | Admin               | 204     | 403, 404      |
(* own department only)
Rules: [ApiController], routes under api/, DTOs only, no PasswordHash, no internal
notes for students, ModelState on POST/PUT, status must be one of the five values
and a legal transition, /api paths return 401/403 (never a redirect).
Bonus candidates: Swagger, per-status count endpoint, Postman script saving the new
query id.

## 5. Postman requirements
Collection "SQMS API", environment with baseUrl (plus token variables).
Per request: >= 1 success + 1 failure case, >= 3 pm.test (status code, response
time, body check). Login runs first and saves tokens. Collection Runner screenshot.
Results table completed. Collection + environment exported as JSON.

## 6. Deliverables
A3: solution (no bin/obj), migrations/SQL, report (features, ER diagram, tables,
screenshots per role, problems and fixes).
A4: updated solution, Postman exports, report (endpoints, screenshots, runner
result, results table, problems and fixes).
Submit one zip named with registration number(s). Late: -10% per day.

## 7. Bonus plan (pending your pick)
Charts on dashboard, in-app notifications (table + navbar badge, no SignalR),
Swagger, status-count endpoint, Postman id-saving script.

## 8. Open items
- Prof's answer: is JWT-only acceptable instead of cookie login in the API?
- Solo or group?
- Separate API project vs Api folder in the same project.
- Final bonus list.