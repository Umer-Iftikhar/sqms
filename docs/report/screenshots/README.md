# Screenshot checklist (Assignment 3 report, section 4)

Save each screenshot as a **PNG in this folder with exactly the file name given**.
The report generator inserts every file it finds here into the right place and keeps a
red "SCREENSHOT PENDING" box for any that are missing, so you can add them in any order.

## Before you start
- Run the app: `dotnet run --project Sqms.Web`, open http://localhost:5165.
- Use one browser window, zoom **100%**, about **1366 x 768** or larger. Keep the size the
  same for every shot. Capture the browser window **with the address bar** (it proves the URL,
  important for the two 404 shots).
- Windows: `Win + Shift + S` -> Window snip, then save as PNG with the name below.
- Take the shots **in this order**: the list is arranged so nothing you do changes the data
  needed by a later shot. Do not submit, assign, close or reopen anything unless the step
  says so.
- All seeded accounts use the password `Pass@123`.
- Seeded queries used below: 1 = ali, Submitted; 2 = ali, Assigned (Computer Science);
  3 = sara, In Progress (Examinations, has an internal note); 4 = sara, Resolved (Computer Science).

## Public pages (logged out)
| File | Page | What to show |
|---|---|---|
| `01-home-anonymous.png` | `/` | Home with Login / Register buttons |
| `02-register-validation.png` | `/Account/Register` | Click **Register** with all fields empty, so the red messages show |
| `03-login.png` | `/Account/Login` | Empty login form |
| `05-access-denied.png` | log in as **ali**, then open `/Admin` | Access denied page |

## Student: ali@sqms.local
| File | Page | What to show |
|---|---|---|
| `s01-my-queries.png` | `/Queries` | My Queries table |
| `s02-new-query-validation.png` | `/Queries/Create` | Click **Submit** with empty fields (messages visible). Do not submit a real query. |
| `s03-details-submitted.png` | `/Queries/Details/1` | Query 1 with Edit and Delete buttons |
| `s04-edit-query.png` | `/Queries/Edit/1` | Edit form. Click **Cancel**, not Save. |

## Student: sara@sqms.local (log out, log in as sara)
| File | Page | What to show |
|---|---|---|
| `s05-details-conversation.png` | `/Queries/Details/3` | Conversation (2 replies; the staff internal note is not shown) and the reply box |
| `s06-resolved-close-reopen.png` | `/Queries/Details/4` | Green "resolved" box with **Yes, close** / **No, reopen**. Do not click them. |
| `s07-ownership-404.png` | `/Queries/Details/1` | ali's query opened by sara: 404 page, **address bar visible** |

## Staff: cs.staff@sqms.local
| File | Page | What to show |
|---|---|---|
| `t01-home-open-count.png` | `/` right after login | Open-query count cards |
| `t02-department-queries.png` | `/Staff` | Department list with the filter form |
| `t03-department-filtered.png` | `/Staff?status=1` | Filtered by Assigned (pick Status = Assigned, click Filter) |
| `t04-details-start-reply.png` | `/Staff/Details/2` | "Start working" button and the reply form with the internal-note checkbox. Do not click. |
| `t06-other-department-404.png` | `/Staff/Details/3` | Examinations query opened by CS staff: 404, **address bar visible** |

## Staff: exam.staff@sqms.local
| File | Page | What to show |
|---|---|---|
| `t05-internal-note.png` | `/Staff/Details/3` | Conversation with the yellow "Internal note" label |

## Admin: admin@sqms.local
| File | Page | What to show |
|---|---|---|
| `a01-dashboard.png` | `/Admin` | Status cards, the two charts and the per-department table (scroll so the charts show) |
| `a02-users.png` | `/Admin/Users` | Users table |
| `a03-add-user.png` | `/Admin/CreateUser` | Choose Role = Staff, leave Department empty, click **Create** so "Staff members must belong to a department." shows. Do not create a user. |
| `a04-edit-user.png` | `/Admin/Users` -> **Edit** on Ahmed Khan | Edit form with role and department. Click **Cancel**. |
| `a05-departments.png` | `/Admin/Departments` | Usage counts; Delete greyed out for departments in use |
| `a06-categories.png` | `/Admin/Categories` | Categories table |
| `a07-all-queries.png` | `/Admin/Queries` | All queries with filters |
| `a08-assign-query.png` | `/Admin/QueryDetails/3` | Conversation with the internal note, Assignment box (Reassign) and Close box. Do not click. |

## Last (changes data, so take it at the end)
| File | Steps |
|---|---|
| `04-login-deactivated.png` | As admin: `/Admin/Users` -> **Deactivate** sara. Log out, try to log in as sara: "Your account has been deactivated." Then log in as admin again and **Activate** sara. |
| `s08-notifications.png` | Do this **after** every other shot (it changes query 2). Log in as **cs.staff**, open `/Staff/Details/2`, click **Start working**. Log out, log in as **ali**: the menu shows **Notifications** with a red **1**. Open `/Notifications` and take the shot (badge and the "New" notification visible). |

When the files are in place, ask Claude to rebuild the report.
