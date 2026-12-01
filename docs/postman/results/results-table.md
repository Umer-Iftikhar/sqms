# SQMS API - Postman collection run results

Run with Newman 6 (Postman's command-line runner) against http://localhost:5253, environment "SQMS Local", 1 iteration.

| Requests | Assertions | Failed | Duration | Avg response |
|---|---|---|---|---|
| 42 | 165 | 0 | 4.9 s | 31 ms |

| # | Request | Method | Endpoint | Expected | Actual | Time (ms) | Tests passed | Result |
|---|---|---|---|---|---|---|---|---|
| 1 | Login - admin | POST | /api/auth/login | 200 | 200 | 297 | 5/5 | Pass |
| 2 | Login - staff, Computer Science | POST | /api/auth/login | 200 | 200 | 71 | 5/5 | Pass |
| 3 | Login - student ali | POST | /api/auth/login | 200 | 200 | 62 | 5/5 | Pass |
| 4 | Login - student sara | POST | /api/auth/login | 200 | 200 | 63 | 5/5 | Pass |
| 5 | Login - wrong password | POST | /api/auth/login | 401 | 401 | 66 | 4/4 | Pass |
| 6 | Login - missing fields | POST | /api/auth/login | 400 | 400 | 6 | 3/3 | Pass |
| 7 | Me - student | GET | /api/auth/me | 200 | 200 | 37 | 3/3 | Pass |
| 8 | Me - no token | GET | /api/auth/me | 401 | 401 | 6 | 5/5 | Pass |
| 9 | Refresh - student | POST | /api/auth/refresh | 200 | 200 | 106 | 4/4 | Pass |
| 10 | Refresh - reuse of a used token | POST | /api/auth/refresh | 401 | 401 | 18 | 4/4 | Pass |
| 11 | Refresh - invalid token | POST | /api/auth/refresh | 401 | 401 | 2 | 4/4 | Pass |
| 12 | List - admin | GET | /api/queries | 200 | 200 | 69 | 4/4 | Pass |
| 13 | List - staff, own department only | GET | /api/queries | 200 | 200 | 27 | 3/3 | Pass |
| 14 | Get by id - staff, own department | GET | /api/queries/2 | 200 | 200 | 86 | 4/4 | Pass |
| 15 | List - student | GET | /api/queries | 403 | 403 | 4 | 4/4 | Pass |
| 16 | List - no token | GET | /api/queries | 401 | 401 | 2 | 4/4 | Pass |
| 17 | Status counts - admin | GET | /api/queries/status-counts | 200 | 200 | 40 | 4/4 | Pass |
| 18 | Status counts - no token | GET | /api/queries/status-counts | 401 | 401 | 2 | 4/4 | Pass |
| 19 | Create - student | POST | /api/queries | 201 | 201 | 115 | 4/4 | Pass |
| 20 | Create - invalid body | POST | /api/queries | 400 | 400 | 2 | 3/3 | Pass |
| 21 | Create - staff | POST | /api/queries | 403 | 403 | 2 | 4/4 | Pass |
| 22 | Get by id - owner | GET | /api/queries/2028 | 200 | 200 | 3 | 5/5 | Pass |
| 23 | Get by id - another student's query | GET | /api/queries/2028 | 404 | 404 | 4 | 4/4 | Pass |
| 24 | Get by id - missing id | GET | /api/queries/999999 | 404 | 404 | 40 | 4/4 | Pass |
| 25 | Add response - owner | POST | /api/queries/2028/responses | 201 | 201 | 41 | 3/3 | Pass |
| 26 | Add response - internal note by student | POST | /api/queries/2028/responses | 400 | 400 | 4 | 4/4 | Pass |
| 27 | Add response - admin | POST | /api/queries/2028/responses | 403 | 403 | 1 | 4/4 | Pass |
| 28 | Add response - another student's query | POST | /api/queries/2028/responses | 404 | 404 | 3 | 4/4 | Pass |
| 29 | Update status - student | PUT | /api/queries/2028/status | 403 | 403 | 2 | 4/4 | Pass |
| 30 | Update status - unknown value | PUT | /api/queries/2028/status | 400 | 400 | 12 | 3/3 | Pass |
| 31 | Update status - illegal transition | PUT | /api/queries/2028/status | 400 | 400 | 13 | 4/4 | Pass |
| 32 | Update status - staff, not their department | PUT | /api/queries/2028/status | 404 | 404 | 9 | 4/4 | Pass |
| 33 | Update status - admin closes | PUT | /api/queries/2028/status | 204 | 204 | 22 | 3/3 | Pass |
| 34 | Get by id - after closing | GET | /api/queries/2028 | 200 | 200 | 8 | 4/4 | Pass |
| 35 | Add response - on a Closed query | POST | /api/queries/2028/responses | 400 | 400 | 3 | 4/4 | Pass |
| 36 | Delete - student | DELETE | /api/queries/2028 | 403 | 403 | 1 | 4/4 | Pass |
| 37 | Delete - admin | DELETE | /api/queries/2028 | 204 | 204 | 18 | 3/3 | Pass |
| 38 | Get by id - after delete | GET | /api/queries/2028 | 404 | 404 | 4 | 4/4 | Pass |
| 39 | Delete - already deleted | DELETE | /api/queries/2028 | 404 | 404 | 3 | 4/4 | Pass |
| 40 | Logout - admin | POST | /api/auth/logout | 204 | 204 | 21 | 3/3 | Pass |
| 41 | Refresh - after logout | POST | /api/auth/refresh | 401 | 401 | 3 | 4/4 | Pass |
| 42 | Logout - no token | POST | /api/auth/logout | 401 | 401 | 1 | 4/4 | Pass |
