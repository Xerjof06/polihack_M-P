# CozyNest - Quick Health & Contract Verification
# Usage: ./scripts/hackathon-check.ps1

Write-Host "=================================================" -ForegroundColor Cyan
Write-Host "🏡 CozyNest Real Estate Agent - Local Pre-Push Check" -ForegroundColor Cyan
Write-Host "=================================================" -ForegroundColor Cyan

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir

$hasGlobalPnpmCmd = $null -ne (Get-Command pnpm.cmd -ErrorAction SilentlyContinue)
$hasGlobalPnpm = $null -ne (Get-Command pnpm -ErrorAction SilentlyContinue)
function Invoke-Pnpm {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Args)
    if ($hasGlobalPnpmCmd) {
        & pnpm.cmd @Args
    } elseif ($hasGlobalPnpm) {
        & pnpm @Args
    } else {
        & npx.cmd pnpm @Args
    }
}

Write-Host "`n[1/7] Verificare structura fisiere & securitate..." -ForegroundColor Yellow
node "$rootDir\scripts\verify-structure.mjs"
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n[2/7] Verificare contracte DTO & dataset-uri Cluj-Napoca..." -ForegroundColor Yellow
node "$rootDir\scripts\verify-contracts.mjs"
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n[3/7] Verificare formatare & lint Frontend (ESLint, Stylelint, Template Classes)..." -ForegroundColor Yellow
Invoke-Pnpm -C "$rootDir\web" format:check
if ($LASTEXITCODE -ne 0) { exit 1 }
Invoke-Pnpm -C "$rootDir\web" lint
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n[4/7] Verificare TypeScript Frontend..." -ForegroundColor Yellow
Invoke-Pnpm -C "$rootDir\web" typecheck
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n[5/7] Rulare Frontend Tests & Production Build..." -ForegroundColor Yellow
Invoke-Pnpm -C "$rootDir\web" test
if ($LASTEXITCODE -ne 0) { exit 1 }
Invoke-Pnpm -C "$rootDir\web" build
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n[6/7] Rulare .NET 10 Build & Deterministic Verification Suite (Unit, API, AG-UI, Golden Scenarios)..." -ForegroundColor Yellow
dotnet build "$rootDir\api\CozyNest.slnx" --no-restore
if ($LASTEXITCODE -ne 0) { exit 1 }
dotnet test "$rootDir\api\CozyNest.slnx" --no-build --filter "Category!=LiveLlmEval" --verbosity minimal
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n[7/7] Verificare formatare C#..." -ForegroundColor Yellow
dotnet format "$rootDir\api\CozyNest.slnx" --verify-no-changes --no-restore
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n=================================================" -ForegroundColor Green
Write-Host "✅ TOTUL ESTE VERDE! Poti face commit si push in siguranta." -ForegroundColor Green
Write-Host "   (Optional live OpenAI evals: dotnet test api/CozyNest.slnx --filter Category=LiveLlmEval)" -ForegroundColor DarkGray
Write-Host "=================================================`n" -ForegroundColor Green
