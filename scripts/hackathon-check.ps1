# PoliHack 2026 - Quick Health & Contract Verification
# Usage: ./scripts/hackathon-check.ps1

Write-Host "=================================================" -ForegroundColor Cyan
Write-Host "🏎️  PoliHack x BMW TechWorks - Local Pre-Push Check" -ForegroundColor Cyan
Write-Host "=================================================" -ForegroundColor Cyan

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = Split-Path -Parent $scriptDir

# 1. Structure Verification
Write-Host "`n[1/4] Verificare structura fisiere & securitate..." -ForegroundColor Yellow
node "$rootDir\scripts\verify-structure.mjs"
if ($LASTEXITCODE -ne 0) {
    Write-Host "`n❌ Verificarea structurii a esuat! Corecteaza erorile inainte de push." -ForegroundColor Red
    exit 1
}

# 2. Vitest Unit & Contract Tests
Write-Host "`n[2/4] Rulare Frontend Tests (Vitest)..." -ForegroundColor Yellow
npm --prefix "$rootDir\client" test
if ($LASTEXITCODE -ne 0) {
    Write-Host "`n❌ Testele Vitest de frontend au esuat!" -ForegroundColor Red
    exit 1
}

# 3. Fast Contract Tests
Write-Host "`n[3/4] Verificare contracte DTO & mock datasets..." -ForegroundColor Yellow
node "$rootDir\scripts\verify-contracts.mjs"
if ($LASTEXITCODE -ne 0) {
    Write-Host "`n❌ Contractele sau mock-urile sunt decalate!" -ForegroundColor Red
    exit 1
}

# 4. .NET Smoke & Integration Tests
Write-Host "`n[4/4] Rulare .NET Smoke & Integration Tests..." -ForegroundColor Yellow
dotnet test "$rootDir\server\PoliHack.Bmw.sln" --verbosity minimal
if ($LASTEXITCODE -ne 0) {
    Write-Host "`n❌ Testele de backend au esuat!" -ForegroundColor Red
    exit 1
}

Write-Host "`n=================================================" -ForegroundColor Green
Write-Host "✅ TOTUL ESTE VERDE! Poti face commit si push in siguranta." -ForegroundColor Green
Write-Host "=================================================`n" -ForegroundColor Green
