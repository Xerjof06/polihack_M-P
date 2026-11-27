import path from 'node:path';

export const ALIASES = [
  ['@Core', 'src/app/core'],
  ['@Shared', 'src/app/shared'],
  ['@Ui', 'src/app/ui'],
  ['@Test', 'src/test'],
  ['@Public', 'public'],
  ['@App', 'src/app'],
];

export const MESSAGES = {
  feature: 'Features cannot import from other features; move the shared piece to shared/ or core/.',
  ui: 'The UI library is generic and imports nothing from the app.',
  core: 'Core and shared never depend on a feature.',
  walk: "Import '{{source}}' through '{{alias}}' instead of a ../../ walk.",
  walkUnknown:
    "Import '{{source}}' through an alias (@App, @Core, @Shared, @Ui, @Test, @Public) instead of a ../../ walk.",
};

const APP_ALIASES = ['@App/', '@Core/', '@Shared/'];
const SOURCE_ROOT = /^(.*)\/src\/(?:app|test)\//;

const toPosix = file => file.split(path.sep).join('/');

function webRoot(filename) {
  return SOURCE_ROOT.exec(toPosix(filename))?.[1] ?? null;
}

function resolveImport(root, filename, source) {
  if (source.startsWith('.')) {
    return toPosix(path.resolve(path.dirname(filename), source));
  }
  for (const [alias, target] of ALIASES) {
    if (source.startsWith(`${alias}/`)) {
      return path.posix.normalize(`${root}/${target}/${source.slice(alias.length + 1)}`);
    }
  }

  return null;
}

function isWalk(source) {
  if (source.startsWith('.')) return path.posix.normalize(source).startsWith('../../');

  return (
    ALIASES.some(([alias]) => source.startsWith(`${alias}/`)) && source.split('/').includes('..')
  );
}

function aliasFor(root, resolved) {
  for (const [alias, target] of ALIASES) {
    const base = `${root}/${target}/`;
    if (resolved.startsWith(base)) return `${alias}/${resolved.slice(base.length)}`;
  }

  return null;
}

function appArea(root, file) {
  const base = `${root}/src/app/`;
  if (!file.startsWith(base)) return null;
  const [top, feature] = file.slice(base.length).split('/');

  return { top, feature: top === 'features' ? feature : undefined };
}

function sourceText(node) {
  if (node?.type === 'Literal' && typeof node.value === 'string') return node.value;
  if (node?.type === 'TemplateLiteral' && node.expressions.length === 0) {
    return node.quasis[0].value.cooked;
  }
  if (node?.type === 'TSLiteralType') return sourceText(node.literal);

  return null;
}

function onEverySource(check) {
  const visit = node => {
    const source = sourceText(node);
    if (source !== null) check(node, source);
  };
  const visitSource = node => visit(node.source);

  return {
    ImportDeclaration: visitSource,
    ExportAllDeclaration: visitSource,
    ExportNamedDeclaration: visitSource,
    ImportExpression: visitSource,
    TSImportType: node => visit(node.argument),
  };
}

const boundaries = {
  meta: {
    type: 'problem',
    docs: { description: 'Keeps features, core, shared and ui apart.' },
    schema: [],
    messages: MESSAGES,
  },
  create(context) {
    const root = webRoot(context.filename);
    if (root === null) return {};
    const importer = appArea(root, toPosix(context.filename));
    if (importer === null) return {};

    return onEverySource((node, source) => {
      const resolved = resolveImport(root, context.filename, source);
      if (resolved === null) return;
      const target = appArea(root, resolved);
      const messageId = violation(importer, target, source);
      if (messageId) context.report({ node, messageId });
    });
  },
};

function violation(importer, target, source) {
  if (importer.top === 'ui') {
    const intoApp = ['core', 'shared', 'features'].includes(target?.top);

    return intoApp || APP_ALIASES.some(alias => source.startsWith(alias)) ? 'ui' : null;
  }
  if (target?.top !== 'features') return null;
  if (importer.top === 'core' || importer.top === 'shared') return 'core';
  if (importer.top === 'features' && target.feature !== importer.feature) return 'feature';

  return null;
}

const noParentWalk = {
  meta: {
    type: 'problem',
    docs: { description: 'Refuses ../../ imports and names the alias to use.' },
    schema: [],
    messages: MESSAGES,
  },
  create(context) {
    const root = webRoot(context.filename);

    return onEverySource((node, source) => {
      if (!isWalk(source)) return;
      const resolved = root === null ? null : resolveImport(root, context.filename, source);
      const alias = resolved === null ? null : aliasFor(root, resolved);
      context.report({
        node,
        messageId: alias === null ? 'walkUnknown' : 'walk',
        data: { source, alias },
      });
    });
  },
};

export default {
  meta: { name: 'bmw-imports' },
  rules: { boundaries, 'no-parent-walk': noParentWalk },
};
