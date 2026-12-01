# Report tools

Scripts that produce the Assignment 3 and 4 reports and the submission zip. They are not part of the application
and add no packages to the solution.

| File | What it does |
|---|---|
| `er.js` | Writes the ER diagram as HTML/SVG (columns, keys and delete rules taken from SqmsDB). |
| `build-report.js` | Builds `../Assignment-No-3-Report.docx`; inserts `../screenshots/<name>.png` when present, otherwise a "SCREENSHOT PENDING" box. |
| `build-api-report.js` | Builds `../Assignment-No-4-Report.docx` (Web API report) the same way, from the Postman collection and the Newman run. |
| `make-zip.ps1` | Builds one submission zip per assignment (`-Assignment 3` or `4`), named with the registration numbers. |
| `word-finish.ps1` | Opens the .docx in Word, fills in the table of contents, saves, exports a PDF. |

## Rebuild (PowerShell, from the repository root)
```powershell
# one-time: the docx library, in a folder OUTSIDE the repository
mkdir $env:TEMP\sqms-report; cd $env:TEMP\sqms-report; npm init -y; npm install docx; cd -

$env:NODE_PATH = "$env:TEMP\sqms-report\node_modules"
node docs\report\tools\build-report.js . docs\report\Assignment-No-3-Report.docx
.\docs\report\tools\word-finish.ps1 -Docx "$PWD\docs\report\Assignment-No-3-Report.docx" -Pdf "$PWD\docs\report\Assignment-No-3-Report.pdf"

# ER diagram (only if the schema changes)
node docs\report\tools\er.js $env:TEMP\er.html
& "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" --headless=new --hide-scrollbars --force-device-scale-factor=2 --window-size=1480,920 --screenshot="$PWD\docs\report\er-diagram.png" "file:///$($env:TEMP -replace '\\','/')/er.html"
```
Word may report "object disconnected" after the PDF export; the document is saved before that.

## Cover page authors
Names and enrollment numbers are read from `docs/report/authors.json`, which is
git-ignored so they are not published. Format:
`[{ "name": "...", "enrollmentNo": "..." }]`. Without the file, the cover shows placeholders.

## Assignment 4 report
```powershell
$env:NODE_PATH = "$env:TEMP\sqms-report\node_modules"
node docs\report\tools\build-api-report.js . docs\report\Assignment-No-4-Report.docx
.\docs\report\tools\word-finish.ps1 -Docx "$PWD\docs\report\Assignment-No-4-Report.docx" -Pdf "$PWD\docs\report\Assignment-No-4-Report.pdf"
```
`build-api-report.js` reads the request list from `docs/postman/SQMS-API.postman_collection.json`,
the actual results from `docs/postman/results/newman-run.json` (re-run Newman first if the API
changed), and screenshots from `../screenshots-api/` (see the README there).

## Submission zips
```powershell
.\docs\report\tools\make-zip.ps1 -Assignment 3   # <regno>_<regno>_Assignment3.zip on the Desktop
.\docs\report\tools\make-zip.ps1 -Assignment 4   # <regno>_<regno>_Assignment4.zip
```
Each zip has that assignment's report (.docx + .pdf) at the top, its extra documents
(ER diagram, or the Postman exports) and the solution in `Code\` without bin/, obj/, .vs/, .git/.
Nothing in the repository is deleted. Full steps: `Instructions.md` in the repository root.
