# Error responses

How the API answers a request it refuses: the body, the codes, the field list and which answers have no body.

## Shape

- A refusal that names a reason answers `application/problem+json` with `status` and `code`, plus `errors` only when
  fields are named.
- `type`, `title`, `detail`, `instance` and `traceId` are omitted; the correlation id is in the `X-Correlation-Id`
  response header.

## Codes

- Codes are lowercase kebab-case strings matching `^[a-z0-9]+(-[a-z0-9]+)*$`.

| Code | Answered when |
|---|---|
| `invalid-request` | Automatic model validation `400`: `errors` names which camelCase fields failed. |
| `unreadable-body` | Field code under `$` when the JSON body cannot be parsed or is missing. |
| `required` | `[Required]` or non-nullable reference validation error. |
| `too-long` | `[MaxLength]` validation error. |
| `too-short` | `[MinLength]` validation error. |
| `invalid-value` | Any other validation attribute or binding failure. |
| `property-not-found` | Requested property does not exist (`422`). |
| `neighborhood-not-found` | Requested neighborhood does not exist (`422`). |
| `invalid-comparison-count` | Comparison request does not contain 2-3 unique property IDs (`422`). |
| `viewing-not-found` | Requested viewing request does not exist (`422`). |
