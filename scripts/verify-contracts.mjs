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
  bold: '\x1b[1m'
};

console.log(`${colors.cyan}${colors.bold}⚡ [Hackathon Fast Contract Tests] Verificare DTO-uri & Mock Datasets...${colors.reset}\n`);

let failed = false;

function assert(condition, message) {
  if (!condition) {
    console.error(`  ${colors.red}✖ FAIL:${colors.reset} ${message}`);
    failed = true;
  } else {
    console.log(`  ${colors.green}✔ PASS:${colors.reset} ${message}`);
  }
}

// 1. Verify Sample Response Mock against AiAnalysisResponse contract
const mockPath = path.join(rootDir, 'client/src/assets/mocks/sample-response.json');
try {
  const content = fs.readFileSync(mockPath, 'utf8');
  const mock = JSON.parse(content);

  assert(typeof mock.isFallback === 'boolean', 'sample-response.json: isFallback este boolean');
  assert(typeof mock.summary === 'string' && mock.summary.length > 5, 'sample-response.json: summary este string valid');
  assert(['OPTIMAL', 'WARNING', 'CRITICAL'].includes(mock.riskOrEfficiencyLevel), 'sample-response.json: riskOrEfficiencyLevel are valoare valida');
  assert(Array.isArray(mock.recommendedActions) && mock.recommendedActions.length > 0, 'sample-response.json: recommendedActions este lista nevida');

  for (const action of mock.recommendedActions) {
    assert(typeof action.title === 'string' && action.title.length > 0, `Action '${action.title || 'untitled'}': titlu valid`);
    assert(typeof action.description === 'string', `Action '${action.title}': descriere valida`);
    assert(['HIGH', 'MEDIUM', 'LOW'].includes(action.priority), `Action '${action.title}': prioritate valida (${action.priority})`);
  }

  assert(Array.isArray(mock.mapPoints) && mock.mapPoints.length > 0, 'sample-response.json: mapPoints este lista nevida');
  for (const pt of mock.mapPoints) {
    assert(typeof pt.label === 'string' && pt.label.length > 0, `MapPoint '${pt.label || 'unnamed'}': label valid`);
    assert(typeof pt.lat === 'number' && pt.lat >= -90 && pt.lat <= 90, `MapPoint '${pt.label}': latitudine valida (${pt.lat})`);
    assert(typeof pt.lng === 'number' && pt.lng >= -180 && pt.lng <= 180, `MapPoint '${pt.label}': longitudine valida (${pt.lng})`);
    assert(['START', 'STATION', 'ALERT', 'DESTINATION'].includes(pt.category), `MapPoint '${pt.label}': categorie valida (${pt.category})`);
  }
} catch (err) {
  assert(false, `Eroare la citirea sample-response.json: ${err.message}`);
}

// 2. Verify Fleet Specs Dataset
const fleetPath = path.join(rootDir, 'shared/datasets/bmw-fleet-specs.json');
try {
  const fleet = JSON.parse(fs.readFileSync(fleetPath, 'utf8'));
  assert(Array.isArray(fleet) && fleet.length >= 3, 'bmw-fleet-specs.json: minim 3 modele BMW definite');
  for (const car of fleet) {
    assert(car.id && car.model && car.usableBatteryKwh > 0 && car.rangeKm > 0, `Vehicul '${car.model || car.id}': specificatii complete`);
  }
} catch (err) {
  assert(false, `Eroare la citirea bmw-fleet-specs.json: ${err.message}`);
}

// 3. Verify Charging Stations Dataset
const stationsPath = path.join(rootDir, 'shared/datasets/ro-charging-stations.json');
try {
  const stations = JSON.parse(fs.readFileSync(stationsPath, 'utf8'));
  assert(Array.isArray(stations) && stations.length >= 5, 'ro-charging-stations.json: minim 5 statii de incarcare');
  for (const st of stations) {
    assert(st.id && st.name && st.city && st.powerKw > 0 && Array.isArray(st.amenities), `Statie '${st.name}': date complete`);
  }
} catch (err) {
  assert(false, `Eroare la citirea ro-charging-stations.json: ${err.message}`);
}

console.log(`\n--------------------------------------------------`);
if (!failed) {
  console.log(`${colors.green}${colors.bold}✔ SUCCES: Toate contractele si mock-urile sunt sincronizate 100%!${colors.reset}`);
  process.exit(0);
} else {
  console.log(`${colors.red}${colors.bold}✖ EROARE: Au fost detectate neconcordante in contractele DTO!${colors.reset}`);
  process.exit(1);
}
