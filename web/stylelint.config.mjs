import { BEM_PATTERN_SOURCE, STATE_PATTERN_SOURCE } from './tools/lint/class-pattern.mjs';

const PX_FROM_4 = /(?:^|[\s(,+*/-])(?:[4-9]|[1-9]\d+)(?:\.\d+)?px\b/;
const ANY_PX = /(?:^|[\s(,+*/-])(?:0*[1-9]\d*(?:\.\d+)?|0*\.\d*[1-9]\d*)px\b/;
const ANY_EM = /(?:^|[\s(,+*/-])(?:0*[1-9]\d*(?:\.\d+)?|0*\.\d*[1-9]\d*)r?em\b/;

export default {
  extends: ['stylelint-config-standard-scss'],
  plugins: ['./tools/stylelint/cozynest-plugin.mjs'],
  ignoreFiles: ['src/styles/1-settings/_variables.scss'],
  rules: {
    'selector-class-pattern': null,
    'cn/class-pattern': [BEM_PATTERN_SOURCE, { statePattern: STATE_PATTERN_SOURCE }],
    'cn/no-comment': true,
    'declaration-no-important': true,
    'color-no-hex': true,
    'color-named': 'never',
    'function-disallowed-list': [
      'rgb',
      'rgba',
      'hsl',
      'hsla',
      'hwb',
      'lab',
      'lch',
      'oklab',
      'oklch',
      'color',
    ],
    'at-rule-disallowed-list': ['media'],
    'scss/dollar-variable-pattern': null,
    'declaration-property-value-disallowed-list': {
      '/^(margin|padding|gap|row-gap|column-gap)/': [PX_FROM_4, ANY_EM],
      '/^font-size$/': [ANY_PX, ANY_EM],
      '/^border(-[a-z]+)*-radius$/': [ANY_PX, ANY_EM],
    },
    'declaration-property-value-allowed-list': {
      '/^font-family$/': [
        /^var\(--font-[a-z]+\)$/,
        /^inherit$/,
        /^variables\.\$[a-zA-Z]+$/,
        /^map\.get\(variables\.\$font-family,/,
      ],
      '/^font$/': [/^inherit$/],
    },
  },
  overrides: [
    {
      files: ['src/styles/2-tools/**/*.scss'],
      rules: {
        'at-rule-disallowed-list': null,
      },
    },
    {
      files: ['src/styles/3-generic/_fonts.scss'],
      rules: {
        'declaration-property-value-disallowed-list': null,
        'declaration-property-value-allowed-list': null,
        'font-family-name-quotes': null,
      },
    },
  ],
};
