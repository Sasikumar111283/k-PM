param(
    [string]$RootPath = "src"
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$scanRoot = Join-Path $repoRoot $RootPath

if (-not (Test-Path $scanRoot)) {
    Write-Error "Scan root '$scanRoot' does not exist."
    exit 2
}

$blockedPatterns = @(
    '(?i)(FromSqlRaw|ExecuteSqlRaw|SqlQueryRaw)\s*\(\s*\$"',
    '(?i)(FromSqlRaw|ExecuteSqlRaw|SqlQueryRaw)\s*\(\s*@?"[^"]*"\s*\+',
    '(?i)(FromSqlRaw|ExecuteSqlRaw|SqlQueryRaw)\s*\(\s*string\.Format\s*\(',
    '(?i)(FromSqlRaw|ExecuteSqlRaw|SqlQueryRaw)\s*\(\s*FormattableString\.Invariant\s*\('
)

$suppressionToken = "security-ci: allow-sql-interpolation"
$violations = New-Object System.Collections.Generic.List[string]

$files = Get-ChildItem -Path $scanRoot -Recurse -File -Include *.cs |
    Where-Object {
        $_.FullName -notmatch "\\bin\\" -and
        $_.FullName -notmatch "\\obj\\"
    }

foreach ($file in $files) {
    $lineNumber = 0
    foreach ($line in Get-Content -Path $file.FullName) {
        $lineNumber++

        if ($line -match $suppressionToken) {
            continue
        }

        foreach ($pattern in $blockedPatterns) {
            if ($line -match $pattern) {
                $relativePath = $file.FullName.Substring($repoRoot.Path.Length + 1)
                $violations.Add("${relativePath}:$lineNumber -> $line")
                break
            }
        }
    }
}

if ($violations.Count -gt 0) {
    Write-Host "Detected SQL interpolation anti-patterns in EF/raw SQL query contexts:" -ForegroundColor Red
    $violations | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }
    Write-Host "Use parameterized EF Core APIs (LINQ, FromSqlInterpolated, ExecuteSqlInterpolated) instead." -ForegroundColor Yellow
    Write-Host "To suppress a confirmed-safe line, add comment token: '$suppressionToken'." -ForegroundColor Yellow
    exit 1
}

Write-Host "No blocked SQL interpolation patterns detected." -ForegroundColor Green
exit 0
