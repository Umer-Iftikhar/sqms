# SQMS tasks (due 21 Dec 2026)

## Phase 0: Setup
[x] Create solution with Core, Web, Api; add project references
[x] Add packages; sample appsettings; user-secrets
[x] .gitignore (bin/obj/.vs/secrets)

## Phase 1: Core
[x] Enums and models (incl. WasReopened)
[x] ApplicationUser + ApplicationDbContext (relationships, Restrict deletes)
[x] First migration, update database
[x] DbSeeder (roles, admin, departments, categories, demo users and queries)
[x] CurrentUser, ServiceResult
[x] QueryService (visibility, ownership, transitions, replies)

## Phase 2: MVC auth
[x] Identity setup in Web, cookie paths
[x] Register (student), login, logout, access denied
[x] IsActive check at login
[x] _Layout with role-based menu

## Phase 3: MVC student
[x] Create, my list, details + conversation
[x] Follow-up, close, reopen once
[x] Edit/delete while Submitted
[x] Ownership checks tested with a second student

## Phase 4: MVC admin
[x] User management, staff-to-department
[x] Department and category CRUD (block delete if in use)
[x] All queries, assign/reassign
[x] Dashboard counts per status and department

## Phase 5: MVC staff
[x] Department list with filters
[x] Reply, status change, internal notes
[x] Open-count on staff home

## Phase 6: MVC wrap-up
[x] Antiforgery + ModelState sweep
[x] Secrets check
[ ] Screenshots per role, ER diagram, MVC report

## Phase 7: API auth
[x] RefreshTokens entity + migration
[x] JWT setup, TokenService, login
[x] Refresh with rotation and reuse detection, logout
[x] 401/403 for /api paths

## Phase 8: API endpoints
[x] DTOs
[x] GET list, GET by id, POST query, PUT status, POST response, DELETE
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