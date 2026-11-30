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
  cyan: '\x1b[36m',
  bold: '\x1b[1m',
};

console.log(`${colors.cyan}${colors.bold}⚡ [Hackathon Fast Contract Tests] Verificare Dataset-uri CarData & KB...${colors.reset}\n`);

let failed = false;

function assert(condition, message) {
  if (!condition) {
    console.error(`  ${colors.red}✖ FAIL:${colors.reset} ${message}`);
    failed = true;
  } else {
    console.log(`  ${colors.green}✔ PASS:${colors.reset} ${message}`);
  }
}

// 1. Verify CarData Telemetry Dataset
const carDataPath = path.join(rootDir, 'shared/datasets/cardata-telemetry.json');
try {
  const vehicles = JSON.parse(fs.readFileSync(carDataPath, 'utf8'));
  assert(Array.isArray(vehicles) && vehicles.length >= 3, 'cardata-telemetry.json: 3 profiluri BMW CarData definite');
  for (const v of vehicles) {
    assert(v.id && v.model && v.osVersion && v.country && typeof v.lastSyncHoursAgo === 'number', `Vehicul CarData '${v.model || v.id}': telemetrie completa`);
  }
} catch (err) {
  assert(false, `Eroare la citirea cardata-telemetry.json: ${err.message}`);
}

// 2. Verify BMW Knowledge Base Dataset
const kbPath = path.join(rootDir, 'shared/datasets/bmw-knowledge-base.json');
try {
  const articles = JSON.parse(fs.readFileSync(kbPath, 'utf8'));
  assert(Array.isArray(articles) && articles.length >= 4, 'bmw-knowledge-base.json: minim 4 cazuri documentate in baza RAG');
  for (const art of articles) {
    assert(art.id && art.title && art.rootCause && Array.isArray(art.resolutionSteps), `Articol KB '${art.id}': structura completa`);
  }
} catch (err) {
  assert(false, `Eroare la citirea bmw-knowledge-base.json: ${err.message}`);
}

console.log(`\n--------------------------------------------------`);
if (!failed) {
  console.log(`${colors.green}${colors.bold}✔ SUCCES: Toate dataset-urile si contractele sunt sincronizate 100%!${colors.reset}`);
  process.exit(0);
} else {
  console.log(`${colors.red}${colors.bold}✖ EROARE: Au fost detectate neconcordante in dataset-uri!${colors.reset}`);
  process.exit(1);
}
