#!/usr/bin/env bash
set -e

# PoliHack 2026 - Quick Health & Contract Verification
# Usage: ./scripts/hackathon-check.sh

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(dirname "$SCRIPT_DIR")"

echo -e "\033[1;36m=================================================\033[0m"
echo -e "\033[1;36m🏎️  PoliHack x BMW TechWorks - Local Pre-Push Check\033[0m"
echo -e "\033[1;36m=================================================\033[0m"

export DOTNET_CLI_TELEMETRY_OPTOUT=1

# 1. Structure Verification
echo -e "\n\033[1;33m[1/4] Verificare structura fisiere & securitate...\033[0m"
node "$ROOT_DIR/scripts/verify-structure.mjs"

# 2. Vitest Unit & Contract Tests
echo -e "\n\033[1;33m[2/4] Rulare Frontend Tests (Vitest)...\033[0m"
npm --prefix "$ROOT_DIR/client" test

# 3. Fast Contract Tests
echo -e "\n\033[1;33m[3/4] Verificare contracte DTO & mock datasets...\033[0m"
node "$ROOT_DIR/scripts/verify-contracts.mjs"

# 4. .NET Smoke & Integration Tests
echo -e "\n\033[1;33m[4/4] Rulare .NET Smoke & Integration Tests...\033[0m"
dotnet test "$ROOT_DIR/server/PoliHack.Bmw.sln" --verbosity minimal

echo -e "\n\033[1;32m=================================================\033[0m"
echo -e "\033[1;32m✅ TOTUL ESTE VERDE! Poti face commit si push in siguranta.\033[0m"
echo -e "\033[1;32m=================================================\033[0m\n"
