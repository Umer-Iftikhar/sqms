# SQMS: how to finish and submit Assignments 3 and 4

This file covers everything left before submission (21 December 2026):

1. one-time setup,
2. Assignment 3: MVC screenshots, rebuild the report,
3. Assignment 4: Postman screenshots, rebuild the report,
4. make one zip per assignment, each with the code and its own documents,
5. final checks and troubleshooting.

All commands are **PowerShell**, run from the repository root
(`D:\project\Student Query Management System\sqms`, the folder that contains `Sqms.slnx`).

The code, the Postman collection and both reports are already written. Only the
**screenshots** are missing; until they are added, each report shows a red
`[SCREENSHOT PENDING: <name>.png]` box where the picture goes. Add the PNG files, rebuild,
and the boxes are replaced automatically.

| | Assignment 3 (MVC) | Assignment 4 (Web API) |
|---|---|---|
| Screenshots go in | `docs\report\screenshots\` | `docs\report\screenshots-api\` |
| Number of screenshots | 27 | 43 (`runner.png` + `pm-01` … `pm-42`); `swagger.png` is already there |
| Report builder | `docs\report\tools\build-report.js` | `docs\report\tools\build-api-report.js` |
| Report output | `docs\report\Assignment-No-3-Report.docx` / `.pdf` | `docs\report\Assignment-No-4-Report.docx` / `.pdf` |
| Zip | `<regno>_<regno>_Assignment3.zip` | `<regno>_<regno>_Assignment4.zip` |

---

## 1. One-time setup

Skip any step that is already done on your machine.

1. **Tools**: .NET 10 SDK, SQL Server LocalDB, Node.js, Postman (desktop app), Microsoft Word.
2. **EF Core tool**: `dotnet tool install --global dotnet-ef`
3. **Database** (creates SqmsDB with all migrations; the seeder fills the demo data when an app starts):
   ```powershell
   dotnet ef database update --project Sqms.Core --startup-project Sqms.Web
   ```
4. **API signing key** (the API refuses to start without it):
   ```powershell
   dotnet user-secrets set "Jwt:Key" "<any random text of at least 32 characters>" --project Sqms.Api
   ```
5. **Report library** (the `docx` package, installed in a temp folder **outside** the repository):
   ```powershell
   mkdir $env:TEMP\sqms-report -Force; cd $env:TEMP\sqms-report; npm init -y; npm install docx; cd -
   ```
6. **Cover page names**: `docs\report\authors.json` (git-ignored) already holds both names and
   enrollment numbers. They are used for the cover page and the zip file names.

Demo accounts (password for all: `Pass@123`):

| Account | Role | Notes |
|---|---|---|
| `admin@sqms.local` | Admin | |
| `cs.staff@sqms.local` | Staff | Computer Science (Ahmed Khan) |
| `exam.staff@sqms.local` | Staff | Examinations |
| `ali@sqms.local` | Student | owns queries 1 and 2 |
| `sara@sqms.local` | Student | owns queries 3 and 4 |

Seeded queries: **1** = ali, Submitted · **2** = ali, Assigned (Computer Science) ·
**3** = sara, In Progress (Examinations, has an internal note) · **4** = sara, Resolved (Computer Science).

### Resetting the demo data
If a screenshot step changed data by mistake (for example you clicked a button that changed a
status), rebuild the database. Close both apps first.
```powershell
dotnet ef database drop --project Sqms.Core --startup-project Sqms.Web --force
dotnet ef database update --project Sqms.Core --startup-project Sqms.Web
dotnet run --project Sqms.Web      # the seeder recreates the accounts and queries 1-4
```

---

## 2. Assignment 3 (MVC web application)

### 2.1 Start the web app
```powershell
dotnet run --project Sqms.Web
```
Open **http://localhost:5165** in a browser.

### 2.2 How to take each screenshot
- Use one browser window at **100 % zoom**, about **1366 × 768** or larger, the same size for every shot.
- Capture the **whole browser window including the address bar** (it proves the URL, which
  matters for the two 404 shots).
- Windows: **Win + Shift + S** → **Window snip** → click the browser → the snip opens in
  Snipping Tool → **Save as** PNG into `docs\report\screenshots\` with **exactly** the file name below.
- **Take the shots in the order of the tables.** The order is arranged so that nothing you do
  changes the data a later shot needs. Do not submit, assign, close or reopen anything unless a
  step says so.

### 2.3 Screenshot list (where each one goes in the report)

The "Report" column is where the picture appears in `Assignment-No-3-Report` (section 4, Screenshots).

**Public pages (logged out)**

| # | File | Open | What must be visible | Report |
|---|---|---|---|---|
| 1 | `01-home-anonymous.png` | `/` | Home page with Login / Register buttons | 4.1, Figure 2 |
| 2 | `02-register-validation.png` | `/Account/Register` | Click **Register** with every field empty so the red messages show | 4.1, Figure 3 |
| 3 | `03-login.png` | `/Account/Login` | Empty login form | 4.1, Figure 4 |
| 4 | `05-access-denied.png` | log in as **ali**, then open `/Admin` | Access denied page | 4.1, Figure 6 |

(`04-login-deactivated.png`, Figure 5, is taken at the very end, see below.)

**Student: log in as `ali@sqms.local`**

| # | File | Open | What must be visible | Report |
|---|---|---|---|---|
| 5 | `s01-my-queries.png` | `/Queries` | My Queries table | 4.2, Figure 7 |
| 6 | `s02-new-query-validation.png` | `/Queries/Create` | Click **Submit** with empty fields; messages visible. Do **not** submit a real query. | 4.2, Figure 8 |
| 7 | `s03-details-submitted.png` | `/Queries/Details/1` | Query 1 with the Edit and Delete buttons | 4.2, Figure 9 |
| 8 | `s04-edit-query.png` | `/Queries/Edit/1` | Edit form. Click **Cancel** afterwards, not Save. | 4.2, Figure 10 |

**Student: log out, log in as `sara@sqms.local`**

| # | File | Open | What must be visible | Report |
|---|---|---|---|---|
| 9 | `s05-details-conversation.png` | `/Queries/Details/3` | Conversation (2 replies; the staff internal note is **not** shown) and the reply box | 4.2, Figure 11 |
| 10 | `s06-resolved-close-reopen.png` | `/Queries/Details/4` | Green "resolved" box with **Yes, close** / **No, reopen**. Do not click them. | 4.2, Figure 12 |
| 11 | `s07-ownership-404.png` | `/Queries/Details/1` | ali's query opened by sara: 404 page, **address bar visible** | 4.2, Figure 13 |

**Staff: log out, log in as `cs.staff@sqms.local`**

| # | File | Open | What must be visible | Report |
|---|---|---|---|---|
| 12 | `t01-home-open-count.png` | `/` right after login | Open-query count cards | 4.3, Figure 15 |
| 13 | `t02-department-queries.png` | `/Staff` | Department list with the filter form | 4.3, Figure 16 |
| 14 | `t03-department-filtered.png` | `/Staff?status=1` | Filtered by Assigned (pick Status = Assigned, click Filter) | 4.3, Figure 17 |
| 15 | `t04-details-start-reply.png` | `/Staff/Details/2` | **Start working** button and the reply form with the internal-note checkbox. Do not click. | 4.3, Figure 18 |
| 16 | `t06-other-department-404.png` | `/Staff/Details/3` | Examinations query opened by CS staff: 404, **address bar visible** | 4.3, Figure 20 |

**Staff: log out, log in as `exam.staff@sqms.local`**

| # | File | Open | What must be visible | Report |
|---|---|---|---|---|
| 17 | `t05-internal-note.png` | `/Staff/Details/3` | Conversation with the yellow "Internal note" label | 4.3, Figure 19 |

**Admin: log out, log in as `admin@sqms.local`**

| # | File | Open | What must be visible | Report |
|---|---|---|---|---|
| 18 | `a01-dashboard.png` | `/Admin` | Status cards **and the two charts** (scroll a little if needed) | 4.4, Figure 21 |
| 19 | `a02-users.png` | `/Admin/Users` | Users table | 4.4, Figure 22 |
| 20 | `a03-add-user.png` | `/Admin/CreateUser` | Choose Role = Staff, leave Department empty, click **Create** so "Staff members must belong to a department." shows. Do not create a user. | 4.4, Figure 23 |
| 21 | `a04-edit-user.png` | `/Admin/Users` → **Edit** on Ahmed Khan | Edit form with role and department. Click **Cancel**. | 4.4, Figure 24 |
| 22 | `a05-departments.png` | `/Admin/Departments` | Usage counts; Delete greyed out for departments in use | 4.4, Figure 25 |
| 23 | `a06-categories.png` | `/Admin/Categories` | Categories table | 4.4, Figure 26 |
| 24 | `a07-all-queries.png` | `/Admin/Queries` | All queries with the filters | 4.4, Figure 27 |
| 25 | `a08-assign-query.png` | `/Admin/QueryDetails/3` | Conversation with the internal note, the Assignment box (Reassign) and the Close box. Do not click. | 4.4, Figure 28 |

**Last two (these change data, so they come at the end)**

| # | File | Steps | Report |
|---|---|---|---|
| 26 | `04-login-deactivated.png` | As admin: `/Admin/Users` → **Deactivate** sara. Log out, try to log in as sara: "Your account has been deactivated." Take the shot. Then log in as admin again and **Activate** sara. | 4.1, Figure 5 |
| 27 | `s08-notifications.png` | Log in as **cs.staff**, open `/Staff/Details/2`, click **Start working**. Log out, log in as **ali**: the menu shows **Notifications** with a red **1**. Open `/Notifications` and take the shot (badge and the "New" notification visible). | 4.2, Figure 14 |

After shot 27, query 2 is In Progress. That is fine for submission; reset the demo data
(section 1) only if you need to retake an earlier shot.

### 2.4 Rebuild the Assignment 3 report
Stop the web app (Ctrl + C), close the report if it is open in Word, then:
```powershell
$env:NODE_PATH = "$env:TEMP\sqms-report\node_modules"
node docs\report\tools\build-report.js . docs\report\Assignment-No-3-Report.docx
.\docs\report\tools\word-finish.ps1 -Docx "$PWD\docs\report\Assignment-No-3-Report.docx" -Pdf "$PWD\docs\report\Assignment-No-3-Report.pdf"
```
- The first command prints `screenshots missing: 0` when every PNG is in place. If it lists
  names, those files are missing or misspelled.
- The second command fills in the table of contents and page numbers, saves the .docx and
  writes the PDF. "Object disconnected" at the end is harmless (the file is already saved).
  If it hangs, see Troubleshooting.
- Open the PDF and check every figure.

---

## 3. Assignment 4 (Web API and Postman)

### 3.1 Start the API
```powershell
dotnet run --project Sqms.Api
```
It listens on **http://localhost:5253**. Swagger UI: http://localhost:5253/swagger.

### 3.2 Import into Postman
1. Postman → **Import** → select both files:
   `docs\postman\SQMS-API.postman_collection.json` and `docs\postman\SQMS-Local.postman_environment.json`.
2. Choose **SQMS Local** in the environment dropdown (top right).
3. The collection has three folders: **1. Auth**, **2. Queries**, **3. Logout** (42 requests).
   Requests depend on each other: the login requests save the tokens and "Create - student"
   saves the new query id, so always go **top to bottom**.

### 3.3 Collection Runner screenshot (`runner.png`)
1. Right-click the **SQMS API** collection → **Run collection**.
2. Keep the default order, **1 iteration**, no delay → **Run SQMS API**.
3. When it finishes, the summary shows **42 requests, 165 tests passed, 0 failed**.
4. **Win + Shift + S** → Window snip → save as `docs\report\screenshots-api\runner.png`.
5. Optional but useful: click **Export Results** and save the file as
   `docs\postman\results\SQMS-API.postman_test_run.json`. It is added to the Assignment 4 zip
   next to the Newman export that is already there.

The collection creates its own query and deletes it at the end, so it can be run as often as you like.

### 3.4 One screenshot per request (`pm-01.png` … `pm-42.png`)
Open each request in order and click **Send**. Each screenshot must show:
- the **request**: verb, URL, and the **Body** tab for POST/PUT,
- the **response status** (for example `201 Created`) and time,
- the **Test Results** tab in the response pane, all green (click it before taking the shot).

Save each one into `docs\report\screenshots-api\` with the name in the table. They appear in
section 7 of `Assignment-No-4-Report` ("Screenshots of every request"), one figure each.

Tip: drag the divider so the request and the response are both visible, and keep the
Postman window the same size for all 42 shots.

| # | File | Folder | Verb | Request | Report (section 7) |
|---|---|---|---|---|---|
| 01 | `pm-01.png` | Auth | POST | Login - admin (200) | Figure 3 |
| 02 | `pm-02.png` | Auth | POST | Login - staff, Computer Science (200) | Figure 4 |
| 03 | `pm-03.png` | Auth | POST | Login - student ali (200) | Figure 5 |
| 04 | `pm-04.png` | Auth | POST | Login - student sara (200) | Figure 6 |
| 05 | `pm-05.png` | Auth | POST | Login - wrong password (401) | Figure 7 |
| 06 | `pm-06.png` | Auth | POST | Login - missing fields (400) | Figure 8 |
| 07 | `pm-07.png` | Auth | GET | Me - student (200) | Figure 9 |
| 08 | `pm-08.png` | Auth | GET | Me - no token (401) | Figure 10 |
| 09 | `pm-09.png` | Auth | POST | Refresh - student (200) | Figure 11 |
| 10 | `pm-10.png` | Auth | POST | Refresh - reuse of a used token (401) | Figure 12 |
| 11 | `pm-11.png` | Auth | POST | Refresh - invalid token (401) | Figure 13 |
| 12 | `pm-12.png` | Queries | GET | List - admin (200) | Figure 14 |
| 13 | `pm-13.png` | Queries | GET | List - staff, own department only (200) | Figure 15 |
| 14 | `pm-14.png` | Queries | GET | Get by id - staff, own department (200) | Figure 16 |
| 15 | `pm-15.png` | Queries | GET | List - student (403) | Figure 17 |
| 16 | `pm-16.png` | Queries | GET | List - no token (401) | Figure 18 |
| 17 | `pm-17.png` | Queries | GET | Status counts - admin (200) | Figure 19 |
| 18 | `pm-18.png` | Queries | GET | Status counts - no token (401) | Figure 20 |
| 19 | `pm-19.png` | Queries | POST | Create - student (201) | Figure 21 |
| 20 | `pm-20.png` | Queries | POST | Create - invalid body (400) | Figure 22 |
| 21 | `pm-21.png` | Queries | POST | Create - staff (403) | Figure 23 |
| 22 | `pm-22.png` | Queries | GET | Get by id - owner (200) | Figure 24 |
| 23 | `pm-23.png` | Queries | GET | Get by id - another student's query (404) | Figure 25 |
| 24 | `pm-24.png` | Queries | GET | Get by id - missing id (404) | Figure 26 |
| 25 | `pm-25.png` | Queries | POST | Add response - owner (201) | Figure 27 |
| 26 | `pm-26.png` | Queries | POST | Add response - internal note by student (400) | Figure 28 |
| 27 | `pm-27.png` | Queries | POST | Add response - admin (403) | Figure 29 |
| 28 | `pm-28.png` | Queries | POST | Add response - another student's query (404) | Figure 30 |
| 29 | `pm-29.png` | Queries | PUT | Update status - student (403) | Figure 31 |
| 30 | `pm-30.png` | Queries | PUT | Update status - unknown value (400) | Figure 32 |
| 31 | `pm-31.png` | Queries | PUT | Update status - illegal transition (400) | Figure 33 |
| 32 | `pm-32.png` | Queries | PUT | Update status - staff, not their department (404) | Figure 34 |
| 33 | `pm-33.png` | Queries | PUT | Update status - admin closes (204) | Figure 35 |
| 34 | `pm-34.png` | Queries | GET | Get by id - after closing (200) | Figure 36 |
| 35 | `pm-35.png` | Queries | POST | Add response - on a Closed query (400) | Figure 37 |
| 36 | `pm-36.png` | Queries | DELETE | Delete - student (403) | Figure 38 |
| 37 | `pm-37.png` | Queries | DELETE | Delete - admin (204) | Figure 39 |
| 38 | `pm-38.png` | Queries | GET | Get by id - after delete (404) | Figure 40 |
| 39 | `pm-39.png` | Queries | DELETE | Delete - already deleted (404) | Figure 41 |
| 40 | `pm-40.png` | Logout | POST | Logout - admin (204) | Figure 42 |
| 41 | `pm-41.png` | Logout | POST | Refresh - after logout (401) | Figure 43 |
| 42 | `pm-42.png` | Logout | POST | Logout - no token (401) | Figure 44 |
If a request fails when sent on its own, you probably skipped an earlier one (a token or the
query id is missing). Run the whole collection once (3.3), then continue from where you were.

`swagger.png` (Figure 45, section 9 "Bonus features") is already in the folder. To retake it,
open http://localhost:5253/swagger and save the shot under the same name.

### 3.5 Optional: refresh the Newman results
The results table in the report (section 8) and Figure 2 come from a command-line run of the
same collection (`docs\postman\results\newman-run.json`). They are up to date. Re-run only if
you change the API:
```powershell
npx newman@6 run docs\postman\SQMS-API.postman_collection.json -e docs\postman\SQMS-Local.postman_environment.json -r cli,json --reporter-json-export docs\postman\results\newman-run.json
node docs\postman\results-table.js docs\postman\results\newman-run.json docs\postman\results\results-table.md $env:TEMP\results.html
```

### 3.6 Rebuild the Assignment 4 report
Stop the API (Ctrl + C), close the report if it is open in Word, then:
```powershell
$env:NODE_PATH = "$env:TEMP\sqms-report\node_modules"
node docs\report\tools\build-api-report.js . docs\report\Assignment-No-4-Report.docx
.\docs\report\tools\word-finish.ps1 -Docx "$PWD\docs\report\Assignment-No-4-Report.docx" -Pdf "$PWD\docs\report\Assignment-No-4-Report.pdf"
```
`screenshots missing: 0` means all 43 pictures were found. Open the PDF and check it.

> The current `Assignment-No-4-Report.pdf` is **out of date** (it was exported before the last
> change to the API error helpers). Rebuilding as above replaces it. The zip script refuses to
> run while a PDF is older than its .docx.

---

## 4. Make the two zip files

Each zip is named with both registration numbers and contains the full solution code plus the
documents for **that** assignment only. Run after both reports are rebuilt:
```powershell
.\docs\report\tools\make-zip.ps1 -Assignment 3
.\docs\report\tools\make-zip.ps1 -Assignment 4
```
They are written to your **Desktop** (add `-OutDir <folder>` to choose another place).

| | `..._Assignment3.zip` | `..._Assignment4.zip` |
|---|---|---|
| Report | `Assignment-No-3-Report.docx` + `.pdf` | `Assignment-No-4-Report.docx` + `.pdf` |
| Extra documents | `ER-diagram.png` | `Postman\`: collection, environment, Newman run export, results table, and the Postman Runner export if you saved it |
| Code | `Code\`: Sqms.slnx, Sqms.Core (models, DbContext, **migrations**, seeder, services), Sqms.Web, Sqms.Api, docs | same |
| Left out | `bin\`, `obj\`, `.vs\`, `.git\`, `.claude\`, user-secrets, `authors.json`, Word lock files, the assignment brief files | same |

Nothing in the repository is deleted: the `bin` and `obj` folders stay on your machine (they
are rebuilt by `dotnet build` anyway), they are just not copied into the zip.

The script stops with a message if a report or its PDF is missing, or if the PDF is older than
the .docx.

Check each zip before submitting: open it, open the PDF, and make sure `Code\Sqms.slnx` is there.
To test that the code builds from the zip: extract it somewhere, then run `dotnet build` in `Code\`.

---

## 5. Final checklist

- [ ] All 27 MVC screenshots in `docs\report\screenshots\`; A3 report rebuilt; `screenshots missing: 0`
- [ ] `runner.png` and `pm-01` … `pm-42` in `docs\report\screenshots-api\`; A4 report rebuilt; `screenshots missing: 0`
- [ ] Both PDFs opened and checked (cover names, table of contents, every figure)
- [ ] `make-zip.ps1 -Assignment 3` and `-Assignment 4` done; both zips opened and checked
- [ ] Tick the remaining lines in `docs\TASKS.md`
- [ ] Rehearse the viva: login flows (cookie and JWT), refresh-token rotation and reuse
      detection, ownership checks (why 404 and not 403), status transitions, notifications

---

## 6. Troubleshooting

| Problem | Fix |
|---|---|
| `word-finish.ps1` hangs or never finishes | Word is waiting on a hidden prompt (usually "start in safe mode?" or document recovery after Word was closed abnormally). Stop the script (Ctrl + C), end any `WINWORD.EXE` without a window in Task Manager, then **open Word normally once**, answer/close the prompt, close Word, and run the script again. |
| `word-finish.ps1` still fails | Do it by hand: open the .docx in Word → right-click the table of contents → **Update Field** → **Update entire table** → Save → **File → Save As → PDF** with the same name in `docs\report\`. |
| `EBUSY: resource busy or locked` when building a report | The .docx is open in Word (or a hidden Word process holds it). Close it and run again. |
| `Cannot find module 'docx'` | Set `$env:NODE_PATH` as shown, or repeat setup step 5. |
| The API stops at start-up about the JWT key | Set the key with user-secrets (setup step 4). |
| Postman: 401 on every request | The environment **SQMS Local** is not selected, or the login requests were not sent first. |
| Port already in use | An earlier `dotnet run` is still running. Close that terminal, or end `Sqms.Web` / `Sqms.Api` in Task Manager. |
| A screenshot shows changed data | Reset the demo data (section 1) and retake the shots from that point on. |
| A picture is missing in the report | Check the file name and folder exactly (lower case, `.png`). The builder prints the names it could not find. |
