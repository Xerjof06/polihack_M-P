# Coding guidelines: API

Rules for every change under `api/`. A review checks the change against this file.

## Build and formatting

- **Build**: `Directory.Build.props` sets `TreatWarningsAsErrors`, `AnalysisLevel` `latest-recommended` and
  `EnforceCodeStyleInBuild`, so every analyzer warning fails `dotnet build`. `Nullable` is enabled in every project.
- **Formatting**: `dotnet format api/Bmw.slnx --verify-no-changes`, run by CI, applies `api/.editorconfig`
  (whitespace, indentation, final newline, `using` order and groups).

## Naming

- Types, methods, properties, constants, enum members: PascalCase. Parameters, locals and local constants: camelCase.
- Private fields `_camelCase`, private static readonly fields included (`_serializerOptions`); private static fields
  `s_camelCase`; constants PascalCase.
- Interfaces `I` + PascalCase. Booleans read `Is`, `Has`, `Can`.
- Service methods are named by what they return or perform (`AnalyzeScenario`, `GetVehicles`), with no `Async` suffix;
  a controller action is named after its HTTP verb or operation (`Get`, `Post`, `GetVehicles`).
- The record an endpoint receives or returns ends in `Dto` (`AiAnalysisResponseDto`); a type nested inside it uses
  `Item` or a domain-specific name without `Dto`.

## Files and braces

- One type per file; the file name matches the type.
- File-scoped namespaces matching the project and folder (`namespace Bmw.Application.Diagnostics;`).
- `using` directives outside the namespace, `System` first and groups separated by a blank line.
- Always brace `if`, `else`, `for`, `foreach`, `while`, `do`, even a one-line body.
- Leave a blank line before every `return` and every control-flow statement, unless it is the first statement of its block.

## Solution layout

Four projects under `api/src`, references pointing inwards only:

- `Bmw.Domain`: domain entities and value objects, no dependency on other projects or packages.
- `Bmw.Application`: DTOs, error primitives (`Outcome<T>`, `Refusal`, `ErrorCode`), service interfaces, MCP toolbox
  and orchestration (`DiagnosticsService`, `HealthService`), adapter interfaces (`ICarDataDatasetProvider`,
  `IKnowledgeBaseProvider`, `IAiCompletionClient`, `IDatasetHealthProbe`) and `DependencyInjection.AddApplication`;
  references `Bmw.Domain` and only `Microsoft.Extensions.*.Abstractions` packages.
- `Bmw.Infrastructure`: JSON dataset loading, dataset health probe, OpenAI client adapter and
  `DependencyInjection.AddInfrastructure`; references `Bmw.Application` and `Bmw.Domain`.
- `Bmw.Api`: the host, controllers, observability (`JsonLogConsoleFormatter`, `RequestCorrelationMiddleware`),
  caching (`EntityTag`), and error handling (`OutcomeResults`, `ValidationRefusals`); references `Bmw.Application`
  and `Bmw.Infrastructure`.

## Type declarations and async

- `sealed` by default on classes; inheritance is opt-in.
- Entities are `sealed class` types with `private set` properties and constructor invariant checks via a private
  `Validate(...)` method.
- `record` for DTOs and value objects; `IReadOnlyList<T>` for lists.
- Async service methods accept `CancellationToken cancellationToken = default` and pass it on; controller actions
  accept `CancellationToken cancellationToken` without a default.

## Logging and errors

- Log through `[LoggerMessage]` partial methods, never `logger.LogWarning(...)` or interpolated strings (CA1848, CA2254).
- Never log secrets, API keys, VINs or exception messages (`Exception.Message` is excluded from `JsonLogConsoleFormatter`).
- Refusals and validation errors answer `application/problem+json` with `status` and `code`, plus `errors` keyed by
  camelCase JSON member path when fields fail validation.
