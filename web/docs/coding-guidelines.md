# Coding guidelines: web

Rules for every change under `web/`.

## Tools

- `pnpm -C web lint`: ESLint (`eslint.config.js`), stylelint over `src/**/*.scss`, then `tools/lint/check-template-classes.mjs`.
- `pnpm -C web format` (Prettier, `.prettierrc`) formats; CI runs `format:check`, `lint`, `typecheck`, `test` and `build`.
- `tsconfig.json`: `strict`, `noUncheckedIndexedAccess`, `noPropertyAccessFromIndexSignature`, `noImplicitOverride`, `noImplicitReturns`, `noUnusedLocals`, `noUnusedParameters`, `strictTemplates`.

## Naming and TypeScript

- Files kebab-case named after their kind: `.component.ts`, `.page.ts`, `.view.ts`, `.directive.ts`, `.service.ts`.
- Classes carry the `Bmw` prefix plus their kind suffix (`BmwDashboardPage`, `BmwStatComponent`).
- Component selectors use `bmw-` kebab-case; directive selectors use `bmw` camelCase attributes (`app-root` is the single root exception).
- Private fields start with `_` (signals included). Constants are `SCREAMING_SNAKE_CASE`.
- No `any`, no `!`, `===` only, `public` / `protected` / `private` explicit on class members.

## Components, Templates, Forms & Async

- Standalone (no `standalone` flag in Angular 22), `ChangeDetectionStrategy.OnPush`.
- No `styleUrl` / `styleUrls` / inline styles or templates: styles live in `src/styles/6-components/`.
- Signal API only (`input()`, `output()`, `model()`, `viewChild()`), never `@Input` / `@Output`.
- Templates use `@if`, `@for` (with `track`), class bindings (never `ngClass` or `ngStyle`).
- Reactive forms only (`FormGroup`, `FormControl`, `Validators`), with `bmwFocusFirstInvalid`.
- Subscriptions end with `takeUntilDestroyed()`. API services extend `BmwBaseApiService` and return raw `HttpClient` observables without `catchError` or fallback logic.
- Pages use `BmwErrorHandlerService` to map `application/problem+json` refusal codes to user messages.

## Structure, Imports & Styling

- `core/` holds app-wide infrastructure (`config/`, `constants/`, `interceptors/`, `layouts/`, `models/`, `services/`).
- `shared/` holds cross-feature helpers (`constants/`, `directives/`).
- `ui/` holds pure design-system primitives with zero imports from `core/`, `shared/` or `features/`.
- `features/<name>/` holds feature routes, constants, models, helpers, services, smart `.page.ts` containers and dumb `.view.ts` views.
- Outside `ui/`, all cross-folder imports use `@App/`, `@Core/`, `@Shared/`, `@Ui/`, `@Test/`, `@Public/`, `@Datasets/`.
- SCSS follows ITCSS (`1-settings` to `7-utilities`) with `@layer`, comment-free files, token variables only, and camelCase BEM `.bmw<Block>__<element>` / `.bmw<Block>--<modifier>` / `.is-<state>`.
