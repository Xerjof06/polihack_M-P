import { readdirSync, readFileSync } from 'node:fs';
import { dirname, join, relative, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { CLASS_PATTERN } from './class-pattern.mjs';

const TEMPLATE_ATTRIBUTE =
  /(?<=[\s<])(\[class\.[^\]\s=]+\]|\[class\]|\[ngClass\]|\[attr\.class\]|\[className\]|ngClass|class)\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'=<>`/]+))/g;

const INTERPOLATION = /\{\{[\s\S]*?\}\}/g;

function lineAt(text, index) {
  let line = 1;
  for (let i = 0; i < index; i += 1) {
    if (text.charCodeAt(i) === 10) {
      line += 1;
    }
  }
  return line;
}

function blankComments(html) {
  return html.replace(/<!--[\s\S]*?-->/g, comment => comment.replace(/[^\n]/g, ' '));
}

function staticTokens(value) {
  return value.split(/\s+/).filter(token => token.length > 0);
}

function patternFindings(tokens, file, line) {
  return tokens
    .filter(className => !CLASS_PATTERN.test(className))
    .map(className => ({ file, line, className, reason: 'pattern' }));
}

export function checkTemplate(html, file) {
  const text = blankComments(html);
  const findings = [];
  for (const match of text.matchAll(TEMPLATE_ATTRIBUTE)) {
    const name = match[1];
    const value = match[2] ?? match[3] ?? match[4] ?? '';
    const line = lineAt(text, match.index);
    if (name.startsWith('[class.')) {
      findings.push(...patternFindings([name.slice('[class.'.length, -1)], file, line));
      continue;
    }
    if (name !== 'class') {
      findings.push({ file, line, className: name, reason: 'dynamic' });
      continue;
    }
    for (const interpolation of value.match(INTERPOLATION) ?? []) {
      findings.push({ file, line, className: interpolation, reason: 'dynamic' });
    }
    findings.push(...patternFindings(staticTokens(value.replace(INTERPOLATION, ' ')), file, line));
  }
  return findings;
}

function hostBlocks(ts) {
  const blocks = [];
  const opener = /\bhost\s*:\s*\{/g;
  for (const match of ts.matchAll(opener)) {
    const start = match.index + match[0].length;
    let depth = 1;
    let index = start;
    let quote = null;
    while (index < ts.length && depth > 0) {
      const char = ts[index];
      if (quote) {
        if (char === '\\') {
          index += 1;
        } else if (char === quote) {
          quote = null;
        }
      } else if (char === "'" || char === '"' || char === '`') {
        quote = char;
      } else if (char === '{') {
        depth += 1;
      } else if (char === '}') {
        depth -= 1;
      }
      index += 1;
    }
    blocks.push({ start, body: ts.slice(start, index - 1) });
  }
  return blocks;
}

const HOST_ENTRY =
  /(?:^|[\s,{])(?:'([^']*)'|"([^"]*)"|([A-Za-z_$][\w$]*))\s*:\s*(?:'([^']*)'|"([^"]*)"|`([^`]*)`)?/g;

export function checkHostMetadata(ts, file) {
  const findings = [];
  for (const { start, body } of hostBlocks(ts)) {
    for (const match of body.matchAll(HOST_ENTRY)) {
      const key = match[1] ?? match[2] ?? match[3];
      const value = match[4] ?? match[5] ?? match[6];
      const line = lineAt(
        ts,
        start + match.index + (match[0].length - match[0].trimStart().length),
      );
      if (key === 'class') {
        if (value === undefined || value.includes('${')) {
          findings.push({ file, line, className: 'class', reason: 'dynamic' });
          continue;
        }
        findings.push(...patternFindings(staticTokens(value), file, line));
        continue;
      }
      if (key.startsWith('[class.') && key.endsWith(']')) {
        findings.push(...patternFindings([key.slice('[class.'.length, -1)], file, line));
        continue;
      }
      if (['[class]', '[ngClass]', '[attr.class]', '[className]'].includes(key)) {
        findings.push({ file, line, className: key, reason: 'dynamic' });
      }
    }
  }
  return findings;
}

function walk(directory) {
  const files = [];
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const path = join(directory, entry.name);
    if (entry.isDirectory()) {
      files.push(...walk(path));
    } else if (entry.isFile()) {
      files.push(path);
    }
  }
  return files;
}

function main() {
  const webRoot = process.argv[2]
    ? resolve(process.argv[2])
    : resolve(dirname(fileURLToPath(import.meta.url)), '../..');
  const appRoot = join(webRoot, 'src', 'app');
  const findings = [];
  for (const path of walk(appRoot).sort()) {
    const file = relative(webRoot, path).split(sep).join('/');
    if (path.endsWith('.html')) {
      findings.push(...checkTemplate(readFileSync(path, 'utf8'), file));
    } else if (path.endsWith('.ts') && !path.endsWith('.spec.ts')) {
      findings.push(...checkHostMetadata(readFileSync(path, 'utf8'), file));
    }
  }
  for (const finding of findings) {
    console.log(`${finding.file}:${finding.line} ${finding.className} ${finding.reason}`);
  }
  process.exitCode = findings.length > 0 ? 1 : 0;
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main();
}
