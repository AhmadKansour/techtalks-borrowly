# Borrowly Equipment API Testing

This guide uses Swagger for manual checks and the existing xUnit suite for repeatable SQL Server integration tests. Use a development database and test accounts.

## 1. Start the backend

Install the .NET 10 SDK and Docker with Compose. Set up the private local environment using [Database Setup](../database/DATABASE_SETUP.md). The host API needs its database connection settings and JWT signing configuration.

Run from the repository root:

```powershell
docker compose up -d db
docker compose ps db
docker compose run --build --rm migrate
dotnet run --project backend/Borrowly.Api --launch-profile http
```

Wait for SQL Server to become healthy before running migrations. Alternatively, with the host database settings configured, run the existing EF CLI migration command from the repository root:

```powershell
dotnet tool restore
dotnet ef database update --project backend/Borrowly.Infrastructure --startup-project backend/Borrowly.Api
```

The equipment module adds no schema migration. See [category seeding](../database/CATEGORY_SEEDING.md) for the migration and seeding lifecycle. If using Compose for the API too, run `docker compose up -d --build backend` instead of the host `dotnet run` command.

Open [host Swagger](http://localhost:5195/swagger/index.html) or [Compose Swagger](http://localhost:8080/swagger/index.html). Use the HTTP development profile. For local demo accounts, explicitly enable Database__SeedTestUsers before starting the host API. Demo account seeding is disabled by default.

## 2. Prepare accounts and fixtures

- Obtain two verified Student accounts, A (owner) and B (viewer), and an Admin account through your team's test-account setup. Use a disposable Student for suspension tests. See [Authentication](AUTHENTICATION.md).
- Execute `POST /api/auth/login` with the chosen account in Swagger. Copy the `accessToken` from the response. Select *`Authorize`*, paste the token, and execute the request. Clear the authorization when switching roles or testing anonymously.
- As A, run `GET /api/v1/categories`. Pick two category IDs and record their names. Use a unique title or description fragment across fixtures so browse results are easy to identify.
- Create one listing with the unique fragment in the title and another in the description. Use different categories and an unrelated listing for the filters. Record IDs, owner tokens, versions and the original create responses.
- For loan scenarios, use a test fixture with a persisted `OnLoan` listing or an `Approved` or `HandedOver` borrowing. Listing endpoints expose availability for reading. They do not create that borrowing fixture.

## 3. Swagger walkthrough

1. *`Categories`` — Execute `GET /api/v1/categories*. Check response order and IDs. Use one returned ID in the create form.
2. *`API-02 Create`` — Execute `POST /api/v1/equipment` with category, title and description from the [reference](EQUIPMENT_API_REFERENCE.md#request-contracts). Check 201, `Available`, the body, and the `Location* header.
3. *`API-01 Mine`` — Execute `GET /api/v1/equipment/mine* as A. Check the new listing and newest-first order. Switch to B and check that A's listing is absent.
4. *`API-04 Detail`` — Execute `GET /api/v1/equipment/{id}` as A and B, using A's new ID. Check category information and the image URL array. Save A's `rowVersion*.
5. *`API-03 Browse`` — As B, execute `GET /api/v1/equipment` with the unique search fragment. Try both categories, both availability values where fixtures exist, all three sort values, and `pageSize=1* with pages 1 and 2. Compare the result with the same request as A.
6. *`API-05 Update`` — As A, execute `PUT /api/v1/equipment/{id}` with all editable fields and the saved version. Verify the changed values, `updatedAt* and the fresh version. Repeat with the old version for 409. Use B's token to check the ownership error.
7. **API-06 Delete** — As B, attempt to delete A's listing and verify 403. As A, delete it and verify 204 with an empty response body. Repeat DELETE and detail for 404, check mine as A, and browse as B for absence.
8. *`Suspension`` — As Admin, execute `POST /api/admin/users/{id}/suspend` for the disposable Student using a JSON `reason`. Retry a listing request with that student's pre-suspension token. Use a separate active Student token to verify that the suspended owner's listings disappear from browse and return 404 by ID. Reactivate the test account with `POST /api/admin/users/{id}/reactivate* when finished.

## 4. Manual test matrix

The entries below are manual Swagger scenarios. Automated execution is recorded separately.

| Test ID | Endpoint | Scenario | Input | Expected Result | Actual Result | Status |
| --- | --- | --- | --- | --- | --- | --- |
| EQ-01 | GET categories | Sorted catalog | Student token | 200, IDs and names in alphabetical order | — | Not Executed |
| EQ-02 | POST equipment | Publish | Valid fields and category | 201, detail Location, Available | — | Not Executed |
| EQ-03 | POST equipment | Missing authentication | No token | 401 UNAUTHORIZED | — | Not Executed |
| EQ-04 | POST equipment | Wrong role | Admin token | 403 FORBIDDEN | — | Not Executed |
| EQ-05 | POST equipment | Invalid category range | categoryId 0 | 400 validation problem | — | Not Executed |
| EQ-06 | POST equipment | Unknown category | Unused positive ID | 404 CATEGORY_NOT_FOUND | — | Not Executed |
| EQ-07 | POST equipment | Invalid details | Blank title or description over 2,000 characters | 400 | — | Not Executed |
| EQ-08 | GET mine | Owner scope | A then B | 200, only each caller's visible rows | — | Not Executed |
| EQ-09 | GET detail | Visible listing | A's ID as B | 200 listing | — | Not Executed |
| EQ-10 | GET detail | Unknown or removed ID | Unused ID or deleted listing ID | 404 EQUIPMENT_NOT_FOUND | — | Not Executed |
| EQ-11 | GET browse | Search and filters | Known fragment, category and status | 200, matching title or description, other students' visible listings only | — | Not Executed |
| EQ-12 | GET browse | Sorting and pagination | All sort values, pageSize 1, pages 1 and 2 | 200, ordered page slices with totals and navigation flags | — | Not Executed |
| EQ-13 | GET browse | Empty or invalid query | Unique nonmatching search, then page 0 | 200 empty items, then 400 | — | Not Executed |
| EQ-14 | PUT detail | Owner update | Valid body and current version | 200, updated data and fresh version | — | Not Executed |
| EQ-15 | PUT detail | Invalid text or category | Blank title, then unused positive category ID | 400, then 404 CATEGORY_NOT_FOUND | — | Not Executed |
| EQ-16 | PUT detail | Non-owner update | A's ID with B's token | 403 EQUIPMENT_NOT_OWNED | — | Not Executed |
| EQ-17 | PUT detail | Stale version | Replay update with original version | 409 CONCURRENCY_CONFLICT | — | Not Executed |
| EQ-18 | PUT / DELETE detail | Active borrowing | Owner token and an active-loan fixture | 409 EQUIPMENT_ACTIVE_BORROWING | — | Not Executed |
| EQ-19 | DELETE detail | Non-owner removal | A's ID with B's token | 403 EQUIPMENT_NOT_OWNED | — | Not Executed |
| EQ-20 | DELETE detail | Owner soft removal | A's ID and token | 204 with an empty body, retained database row with removal metadata | — | Not Executed |
| EQ-21 | DELETE / GET / PUT detail and list routes | Removed listing | Previously removed ID | 404 by ID, omitted from personal list and browse | — | Not Executed |
| EQ-22 | POST equipment | Suspended caller | Token issued before suspension | 401 UNAUTHORIZED | — | Not Executed |
| EQ-23 | GET browse and detail | Suspended owner | Another active Student token | Browse excludes listing, detail 404 | — | Not Executed |

## 5. Automated verification

From the repository root, configure `BORROWLY_TEST_BASE_CONNECTION_STRING` privately for a SQL Server connection targeting `master`. The fixture creates and removes an isolated test database.

```powershell
dotnet test tests/Borrowly.Api.IntegrationTests/Borrowly.Api.IntegrationTests.csproj -c Release --filter FullyQualifiedName~EquipmentListingsIntegrationTests
```

See [EquipmentListingsIntegrationTests](../../tests/Borrowly.Api.IntegrationTests/Functional/EquipmentListingsIntegrationTests.cs) for the test setup and [EquipmentCategoryUpdateTests](../../tests/Borrowly.Domain.Tests/EquipmentCategoryUpdateTests.cs) for category-change domain invariants.

The focused Release run on 2026-11-29 passed all five integration tests against SQL Server after the DELETE correction.

| Test ID | Endpoint | Scenario | Input | Expected Result | Actual Result | Status |
| --- | --- | --- | --- | --- | --- | --- |
| EQ-INT-01 | GET OpenAPI | Equipment operation metadata | Development OpenAPI document | Listed routes, Bearer scheme, request and response metadata | Assertions passed, including the advertised DELETE 204 | Passed |
| EQ-INT-02 | GET categories | Seeded, sorted and idempotent catalog | Fresh database, then partial catalog and repeated seed runs | Ten defaults, custom row and existing ID preserved | Assertions passed | Passed |
| EQ-INT-03 | POST equipment | Validation and authorization | Invalid categories, text and caller roles or states | Expected 400, 401, 403 and 404 responses | Assertions passed | Passed |
| EQ-INT-04 | Equipment CRUD | Owner lifecycle and stale version | Owner and viewer accounts, create/update/delete | Lifecycle assertions including DELETE 204 | DELETE returned 204 and all lifecycle assertions passed | Passed |
| EQ-INT-05 | Equipment browse | Filter, sort, paginate and hide listings | Visible and hidden listings, including one removed in setup | Setup DELETE 204 followed by browse assertions | Setup DELETE returned 204 and all browse assertions passed | Passed |

For database-level seed checks, follow [Category seeding](../database/CATEGORY_SEEDING.md#3-run-and-verify).

