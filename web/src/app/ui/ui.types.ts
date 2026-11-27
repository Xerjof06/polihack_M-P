export const BUTTON_VARIANT = {
  Primary: 'primary',
  Secondary: 'secondary',
  Success: 'success',
} as const;

export type ButtonVariant = (typeof BUTTON_VARIANT)[keyof typeof BUTTON_VARIANT];

export const BUTTON_SIZE = {
  Sm: 'sm',
} as const;

export type ButtonSize = (typeof BUTTON_SIZE)[keyof typeof BUTTON_SIZE];

export const BUTTON_TYPE = {
  Button: 'button',
  Submit: 'submit',
  Reset: 'reset',
} as const;

export type ButtonType = (typeof BUTTON_TYPE)[keyof typeof BUTTON_TYPE];

export const NOTICE_KIND = {
  Info: 'info',
  Success: 'success',
  Warning: 'warning',
  Danger: 'danger',
} as const;

export type NoticeKind = (typeof NOTICE_KIND)[keyof typeof NOTICE_KIND];

export const STATUS_KIND = {
  Neutral: 'neutral',
  Success: 'success',
  Warning: 'warning',
  Danger: 'danger',
} as const;

export type StatusKind = (typeof STATUS_KIND)[keyof typeof STATUS_KIND];

export const STAT_STATUS = {
  Ok: 'ok',
  Warn: 'warn',
  Crit: 'crit',
} as const;

export type StatStatus = (typeof STAT_STATUS)[keyof typeof STAT_STATUS];

export const SKELETON_KIND = {
  Line: 'line',
  Block: 'block',
} as const;

export type SkeletonKind = (typeof SKELETON_KIND)[keyof typeof SKELETON_KIND];
