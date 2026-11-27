import stylelint from 'stylelint';

const {
  createPlugin,
  utils: { report, ruleMessages, validateOptions },
} = stylelint;

const isString = value => typeof value === 'string';

const CLASS_PATTERN_RULE = 'bmw/class-pattern';
const NO_COMMENT_RULE = 'bmw/no-comment';

const classPatternMessages = ruleMessages(CLASS_PATTERN_RULE, {
  expected: (className, blockPattern, statePattern) =>
    `Expected class "${className}" to match the block pattern "${blockPattern}"` +
    (statePattern ? ` or the state pattern "${statePattern}"` : ''),
  interpolated: selector =>
    `Unexpected interpolation in selector "${selector}": a class built with #{} cannot be checked`,
});

const noCommentMessages = ruleMessages(NO_COMMENT_RULE, {
  rejected: 'Unexpected comment: SCSS is comment-free',
});

function isKeyframesRule(node) {
  for (let parent = node.parent; parent; parent = parent.parent) {
    if (parent.type === 'atrule' && /keyframes$/i.test(parent.name)) {
      return true;
    }
  }
  return false;
}

function nearestRuleAncestor(node) {
  for (let parent = node.parent; parent; parent = parent.parent) {
    if (parent.type === 'rule') {
      return parent;
    }
  }
  return null;
}

function resolveSelectors(rule, cache) {
  if (cache.has(rule)) {
    return cache.get(rule);
  }
  const own = rule.selectors.map(selector => selector.trim());
  const ancestor = nearestRuleAncestor(rule);
  let resolved;
  if (!ancestor) {
    resolved = own;
  } else {
    const parents = resolveSelectors(ancestor, cache);
    resolved = [];
    for (const selector of own) {
      for (const parent of parents) {
        resolved.push(
          selector.includes('&') ? selector.replaceAll('&', parent) : `${parent} ${selector}`,
        );
      }
    }
  }
  cache.set(rule, resolved);
  return resolved;
}

function extractClasses(selector) {
  const stripped = selector
    .replace(/#\{[^{}]*\}/g, '')
    .replace(/"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'/g, '')
    .replace(/\[[^\]]*\]/g, '');
  const classes = [];
  for (const match of stripped.matchAll(/\.(-?[A-Za-z_][\w-]*)/g)) {
    classes.push(match[1]);
  }
  return classes;
}

function hasClassInterpolation(selector) {
  let previous;
  let current = selector
    .replace(/#\{[^{}]*\}/g, '#{}')
    .replace(/"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*'/g, '')
    .replace(/\[[^\]]*\]/g, '');
  do {
    previous = current;
    current = current.replace(/\([^().]*\)/g, '');
  } while (current !== previous);
  return current.includes('#{');
}

function classesOf(selectors) {
  const classes = new Set();
  for (const selector of selectors) {
    if (hasClassInterpolation(selector)) {
      continue;
    }
    for (const className of extractClasses(selector)) {
      classes.add(className);
    }
  }
  return classes;
}

const classPatternRule = (primary, secondaryOptions) => (root, result) => {
  const valid = validateOptions(
    result,
    CLASS_PATTERN_RULE,
    { actual: primary, possible: [isString] },
    {
      actual: secondaryOptions,
      possible: { statePattern: [isString] },
      optional: true,
    },
  );
  if (!valid) {
    return;
  }
  const blockPattern = new RegExp(primary);
  const statePatternSource = secondaryOptions?.statePattern;
  const statePattern = statePatternSource ? new RegExp(statePatternSource) : null;
  const cache = new Map();

  root.walkRules(rule => {
    if (isKeyframesRule(rule)) {
      return;
    }
    if (rule.selectors.some(hasClassInterpolation)) {
      report({
        result,
        ruleName: CLASS_PATTERN_RULE,
        message: classPatternMessages.interpolated(rule.selector),
        node: rule,
        word: rule.selector,
      });
      return;
    }
    const resolved = resolveSelectors(rule, cache).filter(
      selector => !hasClassInterpolation(selector),
    );
    const ancestor = nearestRuleAncestor(rule);
    const inherited = ancestor ? classesOf(resolveSelectors(ancestor, cache)) : new Set();
    for (const className of classesOf(resolved)) {
      if (inherited.has(className)) {
        continue;
      }
      if (blockPattern.test(className) || (statePattern && statePattern.test(className))) {
        continue;
      }
      report({
        result,
        ruleName: CLASS_PATTERN_RULE,
        message: classPatternMessages.expected(className, primary, statePatternSource),
        node: rule,
        word: rule.selector,
      });
    }
  });
};

classPatternRule.ruleName = CLASS_PATTERN_RULE;
classPatternRule.messages = classPatternMessages;

const noCommentRule = primary => (root, result) => {
  const valid = validateOptions(result, NO_COMMENT_RULE, { actual: primary, possible: [true] });
  if (!valid) {
    return;
  }
  root.walkComments(comment => {
    report({
      result,
      ruleName: NO_COMMENT_RULE,
      message: noCommentMessages.rejected,
      node: comment,
    });
  });
};

noCommentRule.ruleName = NO_COMMENT_RULE;
noCommentRule.messages = noCommentMessages;

export default [
  createPlugin(CLASS_PATTERN_RULE, classPatternRule),
  createPlugin(NO_COMMENT_RULE, noCommentRule),
];
