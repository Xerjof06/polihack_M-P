#!/usr/bin/env bash
set -e

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(dirname "$SCRIPT_DIR")"

echo -e "\033[1;36m=================================================\033[0m"
echo -e "\033[1;36m🏡 CozyNest Real Estate Agent - Local Pre-Push Check\033[0m"
echo -e "\033[1;36m=================================================\033[0m"

export DOTNET_CLI_TELEMETRY_OPTOUT=1

echo -e "\n\033[1;33m[1/7] Verificare structura fisiere & securitate...\033[0m"
node "$ROOT_DIR/scripts/verify-structure.mjs"

echo -e "\n\033[1;33m[2/7] Verificare contracte DTO & dataset-uri...\033[0m"
node "$ROOT_DIR/scripts/verify-contracts.mjs"

echo -e "\n\033[1;33m[3/7] Verificare formatare & lint Frontend...\033[0m"
pnpm -C "$ROOT_DIR/web" format:check
pnpm -C "$ROOT_DIR/web" lint

echo -e "\n\033[1;33m[4/7] Verificare TypeScript Frontend...\033[0m"
pnpm -C "$ROOT_DIR/web" typecheck

echo -e "\n\033[1;33m[5/7] Rulare Frontend Tests & Build...\033[0m"
pnpm -C "$ROOT_DIR/web" test
pnpm -C "$ROOT_DIR/web" build

echo -e "\n\033[1;33m[6/7] Rulare .NET 10 Build & Tests...\033[0m"
dotnet build "$ROOT_DIR/api/CozyNest.slnx" --no-restore
dotnet test "$ROOT_DIR/api/CozyNest.slnx" --no-build --verbosity minimal

echo -e "\n\033[1;33m[7/7] Verificare formatare C#...\033[0m"
dotnet format "$ROOT_DIR/api/CozyNest.slnx" --verify-no-changes --no-restore

echo -e "\n\033[1;32m=================================================\033[0m"
echo -e "\033[1;32m✅ TOTUL ESTE VERDE! Poti face commit si push in siguranta.\033[0m"
echo -e "\033[1;32m=================================================\033[0m\n"
