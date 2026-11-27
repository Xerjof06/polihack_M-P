export const BEM_PATTERN_SOURCE =
  '^bmw[A-Z][a-zA-Z0-9]*((__[a-z][a-zA-Z0-9]*(-[a-z][a-zA-Z0-9]*)?)|(--[a-z][a-zA-Z0-9]*))?$';

export const STATE_PATTERN_SOURCE = '^(is|has)-[a-z][a-zA-Z0-9]*$';

export const CLASS_PATTERN = new RegExp(`(?:${BEM_PATTERN_SOURCE})|(?:${STATE_PATTERN_SOURCE})`);

export function isValidClass(name) {
  return CLASS_PATTERN.test(name);
}
