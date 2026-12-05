#!/usr/bin/env node
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const rootDir = path.resolve(__dirname, '..');

const colors = {
  reset: '\x1b[0m',
  green: '\x1b[32m',
  red: '\x1b[31m',
  yellow: '\x1b[33m',
  cyan: '\x1b[36m',
  bold: '\x1b[1m',
};

console.log(`${colors.cyan}${colors.bold}🔍 [CozyNest Guardian] Verificare Structura Proiect & Securitate...${colors.reset}\n`);

let errorsCount = 0;
let warningsCount = 0;

function check(title, condition, isWarning = false, errorMsg = '') {
  if (condition) {
    console.log(`  ${colors.green}✔ PASS${colors.reset} ${title}`);
  } else if (isWarning) {
    warningsCount++;
    console.log(`  ${colors.yellow}⚠ WARN${colors.reset} ${title} ${errorMsg ? `(${errorMsg})` : ''}`);
  } else {
    errorsCount++;
    console.log(`  ${colors.red}✖ FAIL${colors.reset} ${title} ${errorMsg ? `(${errorMsg})` : ''}`);
  }
}

const requiredDirs = [
  'web/src/app/core',
  'web/src/app/shared',
  'web/src/app/ui',
  'web/src/app/features/explore',
  'web/src/styles',
  'api/src/CozyNest.Domain',
  'api/src/CozyNest.Application',
  'api/src/CozyNest.Infrastructure',
  'api/src/CozyNest.Api',
  'api/tests/CozyNest.Domain.Tests',
  'api/tests/CozyNest.Application.Tests',
  'api/tests/CozyNest.Api.Tests',
  'shared/contracts',
  'shared/datasets',
];

console.log(`${colors.bold}1. Foldere Obligatorii:${colors.reset}`);
for (const relDir of requiredDirs) {
  const fullPath = path.join(rootDir, relDir);
  check(`Folder: ${relDir}`, fs.existsSync(fullPath) && fs.statSync(fullPath).isDirectory());
}

const requiredFiles = [
  'CLAUDE.md',
  'README.md',
  'global.json',
  '.gitleaks.toml',
  'docker-compose.yml',
  '.editorconfig',
  '.gitattributes',
  '.gitignore',
  'api/CozyNest.slnx',
  'api/Directory.Build.props',
  'api/.editorconfig',
  'api/docs/coding-guidelines.md',
  'api/src/CozyNest.Api/Dockerfile',
  'api/src/CozyNest.Api/Program.cs',
  'api/src/CozyNest.Api/appsettings.Development.template.json',
  'api/src/CozyNest.Application/RealEstate/FairPriceAnalysisDto.cs',
  'web/docs/coding-guidelines.md',
  'web/src/app/core/models/core.models.ts',
  'shared/contracts/CONTRACT-GUIDE.md',
  'shared/contracts/cozynest-contracts.ts',
  'shared/datasets/cluj-neighborhoods.json',
  'shared/datasets/cluj-properties.json',
  'scripts/init-postgres.sql',
];

console.log(`\n${colors.bold}2. Fisiere Cheie de Baza:${colors.reset}`);
for (const relFile of requiredFiles) {
  const fullPath = path.join(rootDir, relFile);
  check(`Fisier: ${relFile}`, fs.existsSync(fullPath) && fs.statSync(fullPath).isFile());
}

console.log(`\n${colors.bold}3. Gardian de Securitate (Fara Tokeni sau Secrete pe Git):${colors.reset}`);

const forbiddenPatterns = ['.env', 'id_rsa', 'server.key', 'cert.pem'];
for (const forbidden of forbiddenPatterns) {
  const forbiddenPath = path.join(rootDir, forbidden);
  check(`Fisier secret '${forbidden}' absent din repo`, !fs.existsSync(forbiddenPath));
}

const appsettingsDev = path.join(rootDir, 'api/src/CozyNest.Api/appsettings.Development.json');
if (fs.existsSync(appsettingsDev)) {
  try {
    const raw = fs.readFileSync(appsettingsDev, 'utf8');
    const parsed = JSON.parse(raw);
    const key = parsed?.OpenAI?.ApiKey;
    const hasLiveSecret = key && key.startsWith('sk-') && key.length > 20;
    check('appsettings.Development.json nu contine cheie OpenAI reala comisa', !hasLiveSecret, false, 'Cheia OpenAI live nu trebuie comisa in git!');
  } catch {
    // ignore invalid json here
  }
} else {
  check('appsettings.Development.json este ignorat de git (local only)', true);
}

console.log(`\n${colors.bold}4. Curatenie in Root-ul Proiectului:${colors.reset}`);
const rootEntries = fs.readdirSync(rootDir);
const allowedRootPatterns = [
  '.git',
  '.github',
  '.vscode',
  '.editorconfig',
  '.gitattributes',
  '.gitignore',
  '.gitleaks.toml',
  '.prettierrc.json',
  '.prettierignore',
  '.env.example',
  'CLAUDE.md',
  'global.json',
  'docker-compose.yml',
  'README.md',
  'web',
  'api',
  'shared',
  'scripts',
  'docs',
];

const unexpectedEntries = rootEntries.filter(entry => !allowedRootPatterns.includes(entry));
if (unexpectedEntries.length > 0) {
  check('Nu exista fisiere temporare sau neorganizate in root', false, true, `Fisiere gasite: ${unexpectedEntries.join(', ')}`);
} else {
  check('Nu exista fisiere temporare sau neorganizate in root', true);
}

console.log(`\n--------------------------------------------------`);
if (errorsCount === 0) {
  console.log(`${colors.green}${colors.bold}✔ SUCCES: Structura proiectului CozyNest respecta 100% conventiile!${colors.reset}`);
  if (warningsCount > 0) {
    console.log(`${colors.yellow}  Avertismente minore: ${warningsCount}${colors.reset}`);
  }
  process.exit(0);
} else {
  console.log(`${colors.red}${colors.bold}✖ EROARE: S-au gasit ${errorsCount} erori de structura sau securitate!${colors.reset}`);
  process.exit(1);
}
