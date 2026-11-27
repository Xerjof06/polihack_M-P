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

console.log(`${colors.cyan}${colors.bold}⚡ [Hackathon Fast Contract Tests] Verificare DTO-uri MCP & Datasets...${colors.reset}\n`);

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
const mockPath = path.join(rootDir, 'web/public/mocks/sample-response.json');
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

  assert(Array.isArray(mock.mcpToolsExecuted) && mock.mcpToolsExecuted.length >= 3, 'sample-response.json: mcpToolsExecuted contine minim 3 apeluri MCP');
  for (const tool of mock.mcpToolsExecuted) {
    assert(typeof tool.toolName === 'string' && tool.toolName.length > 0, `MCP Tool '${tool.toolName}': nume valid`);
    assert(typeof tool.resultSummary === 'string' && tool.resultSummary.length > 0, `MCP Tool '${tool.toolName}': resultSummary valid`);
  }

  assert(mock.generatedTicket && typeof mock.generatedTicket.ticketId === 'string', 'sample-response.json: generatedTicket este prezent si valid');
} catch (err) {
  assert(false, `Eroare la citirea sample-response.json: ${err.message}`);
}

// 2. Verify CarData Telemetry Dataset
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

// 3. Verify BMW Knowledge Base Dataset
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
  console.log(`${colors.green}${colors.bold}✔ SUCCES: Toate contractele MCP si dataset-urile sunt sincronizate 100%!${colors.reset}`);
  process.exit(0);
} else {
  console.log(`${colors.red}${colors.bold}✖ EROARE: Au fost detectate neconcordante in contractele DTO!${colors.reset}`);
  process.exit(1);
}
