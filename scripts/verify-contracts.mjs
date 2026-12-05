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

console.log(`${colors.cyan}${colors.bold}⚡ [CozyNest Contract Tests] Verificare Dataset-uri Cluj-Napoca & Contracte...${colors.reset}\n`);

let failed = false;

function assert(condition, message) {
  if (!condition) {
    console.error(`  ${colors.red}✖ FAIL:${colors.reset} ${message}`);
    failed = true;
  } else {
    console.log(`  ${colors.green}✔ PASS:${colors.reset} ${message}`);
  }
}

const neighborhoodsPath = path.join(rootDir, 'shared/datasets/cluj-neighborhoods.json');
try {
  const neighborhoods = JSON.parse(fs.readFileSync(neighborhoodsPath, 'utf8'));
  assert(Array.isArray(neighborhoods) && neighborhoods.length >= 6, 'cluj-neighborhoods.json: minim 6 cartiere definite');
  const cities = new Set(neighborhoods.map(n => n.city).filter(Boolean));
  assert(cities.has('Cluj-Napoca') && cities.size >= 4, 'cluj-neighborhoods.json: acoperă Cluj-Napoca și alte orașe din România');
  for (const n of neighborhoods) {
    assert(
      n.id && n.name && typeof n.city === 'string' && n.city.trim().length > 0 && typeof n.avgRentPerSqm === 'number' && typeof n.avgBuyPerSqm === 'number',
      `Cartier '${n.name || n.id}' (${n.city || 'fără oraș'}): medii de preț și scoruri complete`,
    );
  }
} catch (err) {
  assert(false, `Eroare la citirea cluj-neighborhoods.json: ${err.message}`);
}

const propertiesPath = path.join(rootDir, 'shared/datasets/cluj-properties.json');
try {
  const properties = JSON.parse(fs.readFileSync(propertiesPath, 'utf8'));
  assert(Array.isArray(properties) && properties.length >= 25, 'cluj-properties.json: minim 25 apartamente realiste definite');
  assert(properties.some(p => p.mode === 'rent') && properties.some(p => p.mode === 'buy'), 'cluj-properties.json: conține atât chirii cât și vânzări');
  assert(properties.some(p => Array.isArray(p.vibeTags) && p.vibeTags.includes('outdated-furniture')), 'cluj-properties.json: conține exemple cu mobilier învechit pentru filtrare vibe');
  assert(properties.some(p => Array.isArray(p.redFlags) && p.redFlags.length >= 2), 'cluj-properties.json: conține exemple capcană cu red flags');
} catch (err) {
  assert(false, `Eroare la citirea cluj-properties.json: ${err.message}`);
}

console.log(`\n--------------------------------------------------`);
if (!failed) {
  console.log(`${colors.green}${colors.bold}✔ SUCCES: Toate dataset-urile si contractele CozyNest sunt sincronizate 100%!${colors.reset}`);
  process.exit(0);
} else {
  console.log(`${colors.red}${colors.bold}✖ EROARE: Au fost detectate neconcordante in dataset-uri!${colors.reset}`);
  process.exit(1);
}
