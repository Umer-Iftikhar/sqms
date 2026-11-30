# SQMS tasks (due 21 Dec 2026)

## Phase 0: Setup
[x] Create solution with Core, Web, Api; add project references
[ ] Add packages; sample appsettings; user-secrets
[ ] .gitignore (bin/obj/.vs/secrets)

## Phase 1: Core
[ ] Enums and models (incl. WasReopened)
[ ] ApplicationUser + ApplicationDbContext (relationships, Restrict deletes)
[ ] First migration, update database
[ ] DbSeeder (roles, admin, departments, categories, demo users and queries)
[ ] CurrentUser, ServiceResult
[ ] QueryService (visibility, ownership, transitions, replies)

## Phase 2: MVC auth
[ ] Identity setup in Web, cookie paths
[ ] Register (student), login, logout, access denied
[ ] IsActive check at login
[ ] _Layout with role-based menu

## Phase 3: MVC student
[ ] Create, my list, details + conversation
[ ] Follow-up, close, reopen once
[ ] Edit/delete while Submitted
[ ] Ownership checks tested with a second student

## Phase 4: MVC admin
[ ] User management, staff-to-department
[ ] Department and category CRUD (block delete if in use)
[ ] All queries, assign/reassign
[ ] Dashboard counts per status and department

## Phase 5: MVC staff
[ ] Department list with filters
[ ] Reply, status change, internal notes
[ ] Open-count on staff home

## Phase 6: MVC wrap-up
[ ] Antiforgery + ModelState sweep
[ ] Secrets check
[ ] Screenshots per role, ER diagram, MVC report

## Phase 7: API auth
[ ] RefreshTokens entity + migration
[ ] JWT setup, TokenService, login
[ ] Refresh with rotation and reuse detection, logout
[ ] 401/403 for /api paths

## Phase 8: API endpoints
[ ] DTOs
[ ] GET list, GET by id, POST query, PUT status, POST response, DELETE
[ ] Role + ownership + department checks, correct status codes

## Phase 9: Postman + report
[ ] Collection, environment, >=3 pm.test per request
[ ] Success + failure case per endpoint
[ ] Runner screenshot, results table, JSON exports
[ ] API report

## Phase 10: Bonus (only if time allows)
[ ] Charts, notifications (DB + badge), Swagger, status-count endpoint,
    Postman id-saving script

## Final
[ ] Remove bin/obj, zip with registration number(s)
[ ] Rehearse viva: auth flows, ownership checks, transitions, refresh rotation