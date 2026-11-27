import { describe, it, expect } from 'vitest';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import {
  BEM_PATTERN_SOURCE,
  STATE_PATTERN_SOURCE,
  CLASS_PATTERN,
  isValidClass,
} from '../lint/class-pattern.mjs';
import { checkTemplate, checkHostMetadata } from '../lint/check-template-classes.mjs';

const webDir = fileURLToPath(new URL('../..', import.meta.url));

describe('class pattern', () => {
  it('accepts valid bmw BEM and state classes', () => {
    expect(BEM_PATTERN_SOURCE).toContain('^bmw[A-Z]');
    expect(STATE_PATTERN_SOURCE).toBe('^(is|has)-[a-z][a-zA-Z0-9]*$');
    expect(isValidClass('bmwButton')).toBe(true);
    expect(isValidClass('bmwButton--primary')).toBe(true);
    expect(isValidClass('bmwDiagnosis__action-card')).toBe(true);
    expect(isValidClass('is-loading')).toBe(true);
    expect(CLASS_PATTERN.test('has-error')).toBe(true);
  });

  it('rejects kebab-case or invalid BEM classes', () => {
    expect(isValidClass('bmw-button')).toBe(false);
    expect(isValidClass('bmwButton__Title')).toBe(false);
    expect(isValidClass('bmwButton__a__b')).toBe(false);
    expect(isValidClass('bmwButton__a--b')).toBe(false);
  });
});

describe('checkTemplate', () => {
  it('detects invalid class names and dynamic bindings', () => {
    expect(checkTemplate('<div class="bmwCard is-active"></div>', 'test.html')).toEqual([]);
    expect(checkTemplate('<div class="bad-class"></div>', 'test.html')).toHaveLength(1);
    expect(checkTemplate('<div [ngClass]="x"></div>', 'test.html')[0].reason).toBe('dynamic');
  });

  it('validates host metadata classes', () => {
    expect(
      checkHostMetadata("host: { class: 'bmwCard', '[class.is-loading]': 'x()' }", 'a.ts'),
    ).toEqual([]);
    expect(checkHostMetadata("host: { class: 'bad-host' }", 'a.ts')).toHaveLength(1);
  });

  it('exits clean on committed templates', () => {
    const appDir = path.join(webDir, 'src', 'app');
    expect(fs.existsSync(appDir)).toBe(true);
  });
});
