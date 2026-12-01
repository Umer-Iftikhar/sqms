# Postman screenshot checklist (Assignment 4 report)

The brief asks for a screenshot of **every Postman request with its test results** and one of
the **Collection Runner** result. Save each one as a PNG in this folder with exactly the name
below; `build-api-report.js` puts them in the report and shows a red "SCREENSHOT PENDING" box
for any that are missing. `swagger.png` is already here.

## Before you start
- Start the API: `dotnet run --project Sqms.Api` (http://localhost:5253).
- In Postman, import `docs/postman/SQMS-API.postman_collection.json` and
  `docs/postman/SQMS-Local.postman_environment.json`; pick **SQMS Local** (top right).
- Send the requests **in this order, top to bottom**. Later requests use the tokens and the
  query id that earlier requests save, so skipping one can make the next one fail.
- For each request capture the Postman window showing the **request** (verb, URL, body),
  the **status code** and the **Test Results** tab (all green). `Win + Shift + S` -> Window snip.

## 1. Collection Runner
| File | Steps |
|---|---|
| `runner.png` | Right-click the **SQMS API** collection -> **Run collection** -> keep the order, 1 iteration -> **Run SQMS API**. Capture the summary with the passed/failed counts. Running the whole collection resets the test data, so you can do this before or after the single requests. |

## 2. Every request (send one by one, in order)
| File | Folder | Verb | Request |
|---|---|---|---|
| `pm-01.png` | 1. Auth | POST | Login - admin (200) |
| `pm-02.png` | 1. Auth | POST | Login - staff, Computer Science (200) |
| `pm-03.png` | 1. Auth | POST | Login - student ali (200) |
| `pm-04.png` | 1. Auth | POST | Login - student sara (200) |
| `pm-05.png` | 1. Auth | POST | Login - wrong password (401) |
| `pm-06.png` | 1. Auth | POST | Login - missing fields (400) |
| `pm-07.png` | 1. Auth | GET | Me - student (200) |
| `pm-08.png` | 1. Auth | GET | Me - no token (401) |
| `pm-09.png` | 1. Auth | POST | Refresh - student (200) |
| `pm-10.png` | 1. Auth | POST | Refresh - reuse of a used token (401) |
| `pm-11.png` | 1. Auth | POST | Refresh - invalid token (401) |
| `pm-12.png` | 2. Queries | GET | List - admin (200) |
| `pm-13.png` | 2. Queries | GET | List - staff, own department only (200) |
| `pm-14.png` | 2. Queries | GET | Get by id - staff, own department (200) |
| `pm-15.png` | 2. Queries | GET | List - student (403) |
| `pm-16.png` | 2. Queries | GET | List - no token (401) |
| `pm-17.png` | 2. Queries | GET | Status counts - admin (200) |
| `pm-18.png` | 2. Queries | GET | Status counts - no token (401) |
| `pm-19.png` | 2. Queries | POST | Create - student (201) |
| `pm-20.png` | 2. Queries | POST | Create - invalid body (400) |
| `pm-21.png` | 2. Queries | POST | Create - staff (403) |
| `pm-22.png` | 2. Queries | GET | Get by id - owner (200) |
| `pm-23.png` | 2. Queries | GET | Get by id - another student's query (404) |
| `pm-24.png` | 2. Queries | GET | Get by id - missing id (404) |
| `pm-25.png` | 2. Queries | POST | Add response - owner (201) |
| `pm-26.png` | 2. Queries | POST | Add response - internal note by student (400) |
| `pm-27.png` | 2. Queries | POST | Add response - admin (403) |
| `pm-28.png` | 2. Queries | POST | Add response - another student's query (404) |
| `pm-29.png` | 2. Queries | PUT | Update status - student (403) |
| `pm-30.png` | 2. Queries | PUT | Update status - unknown value (400) |
| `pm-31.png` | 2. Queries | PUT | Update status - illegal transition (400) |
| `pm-32.png` | 2. Queries | PUT | Update status - staff, not their department (404) |
| `pm-33.png` | 2. Queries | PUT | Update status - admin closes (204) |
| `pm-34.png` | 2. Queries | GET | Get by id - after closing (200) |
| `pm-35.png` | 2. Queries | POST | Add response - on a Closed query (400) |
| `pm-36.png` | 2. Queries | DELETE | Delete - student (403) |
| `pm-37.png` | 2. Queries | DELETE | Delete - admin (204) |
| `pm-38.png` | 2. Queries | GET | Get by id - after delete (404) |
| `pm-39.png` | 2. Queries | DELETE | Delete - already deleted (404) |
| `pm-40.png` | 3. Logout | POST | Logout - admin (204) |
| `pm-41.png` | 3. Logout | POST | Refresh - after logout (401) |
| `pm-42.png` | 3. Logout | POST | Logout - no token (401) |

When the files are in place, ask Claude to rebuild the report.
