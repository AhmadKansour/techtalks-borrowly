# Borrowly Equipment API Reference

Base routes use `/api/v1`. All operations require `Authorization: Bearer <accessToken>` for a verified, active `Student`. Obtain the token from `/api/auth/login`. The `API-01` through `API-06` labels come from the implementation brief. The checked-in [PRD](../PRD.md) is empty, so a PRD section reference is unavailable for each operation. The category route has no assigned operation ID.

## Endpoint summary

| Operation ID | Method | Route | Purpose and access | Runtime success |
| --- | --- | --- | --- | --- |
| API-01 | GET | `/api/v1/equipment/mine` | List the caller's visible equipment | 200 equipment array |
| API-02 | POST | `/api/v1/equipment` | Publish a listing owned by the caller | 201 equipment object and `Location` |
| API-03 | GET | `/api/v1/equipment` | Browse other students' visible equipment | 200 paged equipment object |
| API-04 | GET | `/api/v1/equipment/{id}` | Read a visible listing, including the caller's own | 200 equipment object |
| API-05 | PUT | `/api/v1/equipment/{id}` | Replace editable details of the caller's listing | 200 updated equipment object |
| API-06 | DELETE | `/api/v1/equipment/{id}` | Soft-remove the caller's listing | 204 No Content |
| — | GET | `/api/v1/categories` | Read all categories alphabetically | 200 category array |

Image-management routes are pending. Equipment responses include existing image URLs.

## Request contracts

The `id` for API-04, API-05, and API-06 is a 32-bit integer route parameter. Supply the listing's `equipmentId`. The integer route constraint rejects non-integer paths at routing. API-01, API-04, API-06 and category retrieval take no request body or query parameters. API-02 and API-05 take JSON bodies and have no query parameters. Only API-03 accepts the browse query and takes no body.

### API-02 and API-05 body fields

| Field | Type | Validation |
| --- | --- | --- |
| `categoryId` | integer | Required, 1 through 2,147,483,647. Must reference an existing category |
| `title` | string | Required, nonblank, at most 120 characters |
| `description` | string | Required, nonblank, at most 2,000 characters |
| `rowVersion` | Base64 string or null | Optional on API-05 only. Must decode to exactly eight bytes. Copy the version from the last read |

MVC validates the input lengths. The service trims title and description before saving. The authenticated identity supplies ownership. The routes do not accept availability, images, or audit values as editable fields.

API-02 example:

```json
{"categoryId":3,"title":"Scientific calculator","description":"Includes a protective case."}
```

API-05 example:

```json
{"categoryId":3,"title":"Scientific calculator with case","description":"Includes batteries.","rowVersion":"AAAAAAAAB9E="}
```

### API-03 query parameters

| Parameter | Type | Default | Validation and behavior |
| --- | --- | --- | --- |
| `search` | string | omitted | Maximum 120 characters. Trimmed substring match on title or description. Whitespace-only input applies no search |
| `categoryId` | integer | omitted | Positive 32-bit integer. Unknown IDs yield an empty result |
| `availabilityStatus` | enum | omitted | Use `Available` or `OnLoan`. Bound enum value must be defined |
| `sortBy` | string | `newest` | `newest`, `oldest`, or `title`. Trimmed and compared without case |
| `page` | integer | 1 | Positive, one-based |
| `pageSize` | integer | 10 | 1 to 100 |

The offset `(page - 1) × pageSize` must fit in a 32-bit signed integer. Example request:

```http
GET /api/v1/equipment?search=calculator&categoryId=3&availabilityStatus=Available&sortBy=title&page=1&pageSize=10
```

## Success responses

### Shared equipment object

API-02 returns this object with HTTP 201 and a `Location` header targeting API-04 on the current host. API-04 returns the current object with HTTP 200. API-05 returns the updated object with HTTP 200, a new `updatedAt` and a fresh `rowVersion`.

```json
{
  "equipmentId": 42,
  "ownerId": 7,
  "categoryId": 3,
  "categoryName": "Calculators",
  "title": "Scientific calculator",
  "description": "Includes a protective case.",
  "availabilityStatus": "Available",
  "createdAt": "2026-11-29T10:00:00Z",
  "updatedAt": null,
  "rowVersion": "AAAAAAAAB9E=",
  "imageUrls": []
}
```

IDs are integers. Timestamps serialize as ISO 8601 date-time strings, with `updatedAt` nullable. Clients may receive timestamps without a zone suffix after SQL Server materialization. `rowVersion` is a Base64 string. `availabilityStatus` is a string and `imageUrls` is an ordered string array.

### API-01, API-03, API-06 and categories

- API-01 returns a JSON array of the shared equipment objects, newest first. Example for a student without visible listings is `[]`.
- API-03 returns `items`, an array of the same objects, and the pagination metadata below. `totalCount` counts the filtered rows before pagination. `totalPages` rounds up. `hasNextPage` tests `page < totalPages`, and `hasPreviousPage` tests `page > 1`, including pages beyond the end.
- API-06 returns HTTP 204 No Content with an empty body.
- Categories return integer `categoryId` and string `name`. Load these IDs dynamically.

Empty browse response:

```json
{"items":[],"page":1,"pageSize":10,"totalCount":0,"totalPages":0,"hasNextPage":false,"hasPreviousPage":false}
```

Category response example:

```json
[{"categoryId":8,"name":"Books"},{"categoryId":3,"name":"Calculators"}]
```

## Error responses

| Operation | Status | Code or response type | Condition |
| --- | --- | --- | --- |
| All | 401 | `UNAUTHORIZED` | Missing token, invalid claims, expired token, or invalidated session, including suspended or deleted accounts |
| All | 403 | `FORBIDDEN` | Authenticated caller lacks the Student role |
| API-01–06 | 403 | `EQUIPMENT_ACCESS_DENIED` | Equipment service's active-student check fails |
| API-02, API-03, API-05 | 400 | MVC validation problem details | Binding or annotation failure, such as malformed JSON, invalid query or a required field missing |
| API-02, API-05 | 400 | `INVALID_CATEGORY_ID`, `INVALID_EQUIPMENT_TITLE`, `INVALID_EQUIPMENT_DESCRIPTION` | Service validation of ID or trimmed details |
| API-03 | 400 | `VALIDATION_ERROR` | Service query validation, including unsupported sort or offset overflow |
| API-02, API-05 | 404 | `CATEGORY_NOT_FOUND` | Positive ID does not identify a category |
| API-04–06 | 404 | `EQUIPMENT_NOT_FOUND` | Listing missing, removed, or hidden by owner status |
| API-05–06 | 403 | `EQUIPMENT_NOT_OWNED` | Visible listing belongs to another student |
| API-05–06 | 409 | `EQUIPMENT_ACTIVE_BORROWING` | Listing is `OnLoan` or has an `Approved` or `HandedOver` borrowing |
| API-05–06 | 409 | `CONCURRENCY_CONFLICT` | Database save raced another write, or PUT supplied a stale version |

Routing failures may return 404 before the action, without `EQUIPMENT_NOT_FOUND`. Typed application errors use the shared error envelope:

```json
{"statusCode":404,"code":"CATEGORY_NOT_FOUND","message":"Category with ID 2147483647 was not found.","traceId":"example-trace-id"}
```

MVC validation problems use an `errors` object instead of the shared `code` field.

## Business rules, persistence, and retries

| Operation | Database effects and business rules | Retry and concurrency behavior |
| --- | --- | --- |
| API-01 | Read-only. Returns active caller's visible rows by creation time and ID descending. No pagination | Safe to repeat. Results can reflect intervening changes |
| API-02 | Inserts an `Available` listing with the authenticated owner, supplied category and UTC creation time | Each successful POST inserts a row. There is no idempotency key |
| API-03 | Read-only. Excludes own listings, removed listings and suspended or deleted owners. Counts and fetches pages in separate queries | Safe to repeat. Intervening writes may shift pages or cause count and items to reflect different moments |
| API-04 | Read-only. Includes visible category and ordered image URLs, irrespective of listing ownership | Safe to repeat. Use the latest version before editing |
| API-05 | Owner-only. Updates title, description, category and `UpdatedAt`. Active borrowings block changes | A stale supplied version returns 409. Without a version, repeated requests can update timestamps and versions again. EF Core checks for write races in both cases |
| API-06 | Owner-only. Sets removal metadata, including reason `Removed by owner.`. Retains images and borrowing history, removes listing from subsequent reads | A successful removal leaves the same final state on repeat, but the retry returns 404. EF Core checks the tracked version for write races |
| Categories | Read-only. Orders catalog rows by name | Safe to repeat. Catalog changes appear on subsequent reads |

See the [module guide](EQUIPMENT_LISTINGS.md) and [Swagger testing guide](EQUIPMENT_TESTING.md) for lifecycle and verification details.

