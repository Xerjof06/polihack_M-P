# PoliHack 2026 - Quick Health & Contract Verification
# Usage: ./scripts/hackathon-check.ps1

Write-Host "=================================================" -ForegroundColor Cyan
Write-Host "🏎️  PoliHack x BMW TechWorks - Local Pre-Push Check" -ForegroundColor Cyan
Write-Host "=================================================" -ForegroundColor Cyan

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir

# 1. Structure Verification
Write-Host "`n[1/7] Verificare structura fisiere & securitate..." -ForegroundColor Yellow
node "$rootDir\scripts\verify-structure.mjs"
if ($LASTEXITCODE -ne 0) {
    Write-Host "`n❌ Verificarea structurii a esuat!" -ForegroundColor Red
    exit 1
}

# 2. Fast Contract Tests
Write-Host "`n[2/7] Verificare contracte DTO & mock datasets..." -ForegroundColor Yellow
node "$rootDir\scripts\verify-contracts.mjs"
if ($LASTEXITCODE -ne 0) {
    Write-Host "`n❌ Contractele sau mock-urile sunt decalate!" -ForegroundColor Red
    exit 1
}

# 3. Web Format & Lint
Write-Host "`n[3/7] Verificare formatare & lint Frontend (ESLint, Stylelint, Template Classes)..." -ForegroundColor Yellow
pnpm -C "$rootDir\web" format:check
if ($LASTEXITCODE -ne 0) { exit 1 }
pnpm -C "$rootDir\web" lint
if ($LASTEXITCODE -ne 0) { exit 1 }

# 4. Web Typecheck
Write-Host "`n[4/7] Verificare TypeScript Frontend..." -ForegroundColor Yellow
pnpm -C "$rootDir\web" typecheck
if ($LASTEXITCODE -ne 0) { exit 1 }

# 5. Web Tests & Build
Write-Host "`n[5/7] Rulare Frontend Tests & Production Build..." -ForegroundColor Yellow
pnpm -C "$rootDir\web" test
if ($LASTEXITCODE -ne 0) { exit 1 }
pnpm -C "$rootDir\web" build
if ($LASTEXITCODE -ne 0) { exit 1 }

# 6. .NET Build, Tests & Format
Write-Host "`n[6/7] Rulare .NET 10 Build, Tests & Format Check..." -ForegroundColor Yellow
dotnet build "$rootDir\api\Bmw.slnx" --no-restore
if ($LASTEXITCODE -ne 0) { exit 1 }
dotnet test "$rootDir\api\Bmw.slnx" --no-build --verbosity minimal
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n[7/7] Verificare formatare C#..." -ForegroundColor Yellow
dotnet format "$rootDir\api\Bmw.slnx" --verify-no-changes --no-restore
if ($LASTEXITCODE -ne 0) { exit 1 }

Write-Host "`n=================================================" -ForegroundColor Green
Write-Host "✅ TOTUL ESTE VERDE! Poti face commit si push in siguranta." -ForegroundColor Green
Write-Host "=================================================`n" -ForegroundColor Green
