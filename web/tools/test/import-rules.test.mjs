import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { ESLint } from 'eslint';
import tseslint from 'typescript-eslint';
import { MESSAGES } from '../lint/import-rules.mjs';

const webDir = fileURLToPath(new URL('../..', import.meta.url));
const appDir = path.join(webDir, 'src', 'app');
const testDir = path.join(webDir, 'src', 'test');
const BOUNDARIES = 'bmw-imports/boundaries';
const WALK = 'bmw-imports/no-parent-walk';
const PARENT_IMPORT = /(?:\bfrom\s+|\bimport\s*\(\s*|^\s*import\s+)['"`](\.\.\/[^'"`]*)['"`]/gm;

function walkFiles(dir, acc = []) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) walkFiles(full, acc);
    else if (full.endsWith('.ts')) acc.push(full);
  }
  return acc;
}

describe('path aliases and no parent imports', () => {
  it('web/tsconfig.json maps aliases to existing folders', () => {
    const config = JSON.parse(fs.readFileSync(path.join(webDir, 'tsconfig.json'), 'utf8'));
    const paths = config.compilerOptions.paths;
    expect(paths['@Core/*']).toEqual(['./src/app/core/*']);
    expect(paths['@Shared/*']).toEqual(['./src/app/shared/*']);
    expect(paths['@Ui/*']).toEqual(['./src/app/ui/*']);
    expect(paths['@Test/*']).toEqual(['./src/test/*']);
    expect(paths['@Public/*']).toEqual(['./public/*']);
  });

  it('no TypeScript file outside ui/ imports a path starting with ../', () => {
    const uiDir = path.join(appDir, 'ui') + path.sep;
    const files = [...walkFiles(appDir), ...walkFiles(testDir)].filter(f => !f.startsWith(uiDir));
    const offenders = files.flatMap(file =>
      [...fs.readFileSync(file, 'utf8').matchAll(PARENT_IMPORT)].map(
        m => `${path.relative(webDir, file)}: ${m[1]}`,
      ),
    );
    expect(offenders).toEqual([]);
  });
});

describe('ESLint import boundary rules', () => {
  let root;
  let eslint;

  beforeAll(() => {
    root = fs.mkdtempSync(path.join(os.tmpdir(), 'bmw-imports-'));
    const fixtures = {
      'src/app/features/a/cross.ts': "import { B } from '@App/features/b/constants';",
      'src/app/ui/x/core-alias.ts': "import { C } from '@Core/constants';",
      'src/app/core/x/feature-alias.ts': "import { F } from '@App/features/a/constants';",
      'src/app/core/x/walk.ts': "import { S } from '../../shared/constants';",
      'src/app/features/a/ok.ts': "import { C } from '@Core/constants';",
    };
    for (const [file, code] of Object.entries(fixtures)) {
      fs.mkdirSync(path.dirname(path.join(root, file)), { recursive: true });
      fs.writeFileSync(path.join(root, file), `${code}\n`);
    }
    eslint = new ESLint({
      cwd: root,
      overrideConfigFile: path.join(webDir, 'eslint.config.js'),
      overrideConfig: { files: ['**/*.ts'], ...tseslint.configs.disableTypeChecked },
    });
  });

  afterAll(() => fs.rmSync(root, { recursive: true, force: true }));

  async function lint(file) {
    const [result] = await eslint.lintFiles([path.join(root, file)]);
    return result.messages
      .filter(m => m.ruleId === BOUNDARIES || m.ruleId === WALK)
      .map(m => [m.ruleId, m.message]);
  }

  it('enforces feature, ui, core boundaries and no parent walk', async () => {
    expect(await lint('src/app/features/a/cross.ts')).toEqual([[BOUNDARIES, MESSAGES.feature]]);
    expect(await lint('src/app/ui/x/core-alias.ts')).toEqual([[BOUNDARIES, MESSAGES.ui]]);
    expect(await lint('src/app/core/x/feature-alias.ts')).toEqual([[BOUNDARIES, MESSAGES.core]]);
    expect(await lint('src/app/core/x/walk.ts')).toEqual([
      [
        WALK,
        "Import '../../shared/constants' through '@Shared/constants' instead of a ../../ walk.",
      ],
    ]);
    expect(await lint('src/app/features/a/ok.ts')).toEqual([]);
  }, 60_000);
});
