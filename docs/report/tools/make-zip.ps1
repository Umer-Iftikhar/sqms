param(
    [Parameter(Mandatory = $true)][ValidateSet("3", "4")][string]$Assignment,
    [string]$OutDir = (Join-Path $env:USERPROFILE "Desktop")
)
# Builds the submission zip for ONE assignment, named with the registration numbers from
# docs/report/authors.json (brief: "a single compressed file named with your registration number(s)").
#
#   .\docs\report\tools\make-zip.ps1 -Assignment 3   ->  <regno>_<regno>_Assignment3.zip
#   .\docs\report\tools\make-zip.ps1 -Assignment 4   ->  <regno>_<regno>_Assignment4.zip
#
# Each zip contains:
#   Assignment-No-N-Report.docx / .pdf      the report for that assignment (top level, easy to find)
#   Postman\  (Assignment 4 only)           collection, environment and test-run exports
#   ER-diagram.png (Assignment 3 only)
#   Code\                                   the whole solution WITHOUT bin/, obj/, .vs/, .git/
# Nothing in the repository is deleted or changed.

$ErrorActionPreference = "Stop"
$repo = (Get-Location).Path
if (-not (Test-Path (Join-Path $repo "Sqms.slnx"))) { throw "Run this from the repository root (the folder with Sqms.slnx)." }

$authors = Get-Content (Join-Path $repo "docs\report\authors.json") -Raw | ConvertFrom-Json
$regNos = ($authors | ForEach-Object { $_.enrollmentNo }) -join "_"
$name = "${regNos}_Assignment$Assignment"
$zip = Join-Path $OutDir "$name.zip"

# ---- the report must exist, and the PDF must be newer than the .docx ----
$report = Join-Path $repo "docs\report\Assignment-No-$Assignment-Report"
foreach ($ext in ".docx", ".pdf") {
    if (-not (Test-Path "$report$ext")) { throw "Missing $report$ext. Build the report first (Instructions.md)." }
}
if ((Get-Item "$report.pdf").LastWriteTime -lt (Get-Item "$report.docx").LastWriteTime) {
    throw "The PDF is older than the .docx. Run word-finish.ps1 (or Save As PDF in Word) first."
}

$stage = Join-Path $env:TEMP "sqms-submission\$name"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -Confirm:$false }
New-Item -ItemType Directory -Force $stage | Out-Null

# ---- Code\: the solution. Reports, screenshots and Postman files are added separately below. ----
$skipDirs = @("bin", "obj", ".vs", ".git", ".claude", "node_modules", "TestResults",
              (Join-Path $repo "docs\report"), (Join-Path $repo "docs\postman"))
$skipFiles = @("~`$*", "*.user", "secrets.json", "authors.json",
               "Assignment-No-*-2*.docx", "Assignment-No-*-Progress-Report.docx")
# robocopy: /E all subfolders, /XD skip folders, /XF skip files. Exit codes below 8 mean success.
robocopy $repo (Join-Path $stage "Code") /E /XD $skipDirs /XF $skipFiles /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy failed with exit code $LASTEXITCODE" }

# ---- documents for this assignment ----
Copy-Item "$report.docx", "$report.pdf" $stage
if ($Assignment -eq "3") {
    Copy-Item (Join-Path $repo "docs\report\er-diagram.png") (Join-Path $stage "ER-diagram.png")
} else {
    $postman = Join-Path $stage "Postman"
    New-Item -ItemType Directory -Force $postman | Out-Null
    Copy-Item (Join-Path $repo "docs\postman\SQMS-API.postman_collection.json"), `
              (Join-Path $repo "docs\postman\SQMS-Local.postman_environment.json") $postman
    # Test-run exports: from the Postman app (if saved) and from Newman.
    Get-ChildItem (Join-Path $repo "docs\postman\results") -File |
        Where-Object { $_.Name -match '\.(json|png|md|txt)$' } |
        Copy-Item -Destination $postman
}

if (Test-Path $zip) { Remove-Item $zip -Force -Confirm:$false }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
Remove-Item $stage -Recurse -Force -Confirm:$false

"written $zip"
"size: {0:N1} MB" -f ((Get-Item $zip).Length / 1MB)
exit 0   # robocopy leaves 1 ("files copied") in $LASTEXITCODE; the zip was made
