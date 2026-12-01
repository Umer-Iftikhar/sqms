param([string]$OutDir = (Join-Path $env:USERPROFILE "Desktop"))
# Builds the submission zip, named with the registration numbers from docs/report/authors.json
# (brief: "a single compressed file named with your registration number(s)").
# The zip holds the solution WITHOUT bin/, obj/, .vs/ and .git/, plus the reports (.docx/.pdf),
# the ER diagram and the Postman exports. Nothing in the repository is deleted or changed.
# Run from the repository root:  .\docs\report\tools\make-zip.ps1

$repo = (Get-Location).Path
$authors = Get-Content (Join-Path $repo "docs\report\authors.json") -Raw | ConvertFrom-Json
$name = ($authors | ForEach-Object { $_.enrollmentNo }) -join "_"
$zip = Join-Path $OutDir "$name.zip"

# Folders and files that must not be submitted.
$skipDirs = @("bin", "obj", ".vs", ".git", ".claude", "node_modules", "TestResults")
$skipFiles = @("~`$*", "*.user", "secrets.json", "authors.json")

$stage = Join-Path $env:TEMP "sqms-submission\$name"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -Confirm:$false }
New-Item -ItemType Directory -Force $stage | Out-Null

# robocopy: /E all subfolders, /XD skip folders, /XF skip files. Exit codes below 8 mean success.
robocopy $repo $stage /E /XD $skipDirs /XF $skipFiles "Assignment-No-*-2*.docx" "Assignment-No-*-Progress-Report.docx" /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "robocopy failed with exit code $LASTEXITCODE" }

if (Test-Path $zip) { Remove-Item $zip -Force -Confirm:$false }
Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $zip
Remove-Item (Split-Path $stage) -Recurse -Force -Confirm:$false

"written $zip"
"size: {0:N1} MB" -f ((Get-Item $zip).Length / 1MB)
exit 0   # robocopy leaves 1 ("files copied") in $LASTEXITCODE; the zip was made
