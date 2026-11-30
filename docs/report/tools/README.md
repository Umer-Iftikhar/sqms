# Report tools

Scripts that produced the Assignment 3 report. They are not part of the application
and add no packages to the solution.

| File | What it does |
|---|---|
| `er.js` | Writes the ER diagram as HTML/SVG (columns, keys and delete rules taken from SqmsDB). |
| `build-report.js` | Builds `../Assignment-No-3-Report.docx`; inserts `../screenshots/<name>.png` when present, otherwise a "SCREENSHOT PENDING" box. |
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
