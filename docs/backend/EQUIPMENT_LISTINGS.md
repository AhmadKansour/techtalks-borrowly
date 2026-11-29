# Borrowly Equipment Listings

Students publish equipment, manage their own listings, browse other students' listings, and look up categories for listing forms. The [API reference](EQUIPMENT_API_REFERENCE.md) specifies the HTTP contract. The [testing guide](EQUIPMENT_TESTING.md) covers Swagger and SQL Server verification.

## 1. Architecture and source layout

| Layer | Source files | Responsibility |
| --- | --- | --- |
| API | [Controllers](../../backend/Borrowly.Api/Controllers), [Program.cs](../../backend/Borrowly.Api/Program.cs), [exception middleware](../../backend/Borrowly.Api/Middleware/ExceptionHandlingMiddleware.cs) | Equipment and category routes, JWT authentication, Student authorization, request binding, response status codes and OpenAPI |
| Application | [EquipmentService](../../backend/Borrowly.Application/Services/EquipmentService.cs), [CategoryService](../../backend/Borrowly.Application/Services/CategoryService.cs), [interfaces](../../backend/Borrowly.Application/Common/Interfaces), [DTOs](../../backend/Borrowly.Application/DTOs/Equipment), [EquipmentMapper](../../backend/Borrowly.Application/Mappings/EquipmentMapper.cs) | Ownership and visibility decisions, input and borrowing checks, DTO mapping, and persistence contracts |
| Domain | [Equipment](../../backend/Borrowly.Domain/Entities/Equipment.cs), [EquipmentImage](../../backend/Borrowly.Domain/Entities/EquipmentImage.cs), [Category](../../backend/Borrowly.Domain/Entities/Category.cs) | Entities, status enums, mutation methods and invariants |
| Infrastructure | [Repositories](../../backend/Borrowly.Infrastructure/Persistence/Repositories), [configurations](../../backend/Borrowly.Infrastructure/Persistence/Configurations), [UnitOfWork](../../backend/Borrowly.Infrastructure/Persistence/UnitOfWork.cs) | EF Core queries, relationship and row-version mapping, save operations and database initialization |

```mermaid
flowchart LR
    Client[Student client] --> Api[API controllers]
    Api --> App[Application services and DTOs]
    App --> Domain[Domain entities]
    App --> Contracts[Application repository and Unit of Work interfaces]
    Infra[Infrastructure EF Core adapters] -. implements .-> Contracts
    Infra --> Domain
    Infra --> Sql[(SQL Server)]
```

Application DI registers scoped `IEquipmentService → EquipmentService` and `ICategoryService → CategoryService`. Infrastructure DI registers scoped `IEquipmentRepository → EquipmentRepository`, `ICategoryRepository → CategoryRepository`, `IUserRepository` and `IUnitOfWork`. The API resolves the caller through `ICurrentUserService`. See the [Application registration](../../backend/Borrowly.Application/DependencyInjection/ApplicationDependencyInjection.cs) and [Infrastructure registration](../../backend/Borrowly.Infrastructure/DependencyInjection/DependencyInjection.cs).

## 2. Data model and contracts

`Equipment` belongs to one owner and one category and can have multiple images and borrowing requests. SQL Server generates its identifier and eight-byte `RowVersion`. Creation initializes `CreatedAt` in UTC and sets `AvailabilityStatus` to `Available`. Domain updates set `UpdatedAt` in UTC. The availability transition methods are `MarkAsOnLoan()` and `MarkAsAvailable()`. Listing request DTOs expose no availability write field.

`EquipmentImage` stores `ImageId`, `EquipmentId`, `ImageUrl`, `DisplayOrder`, and `UploadedAt`. Its constructor requires a positive equipment ID, a nonblank trimmed URL of at most 500 characters, and nonnegative display order. The API returns image URLs ordered by `DisplayOrder`. `EquipmentMapper` also maps the category name, status string, timestamps, owner ID, and row version. `CategoryService` projects category IDs and names in the repository's alphabetical order.

`CreateEquipmentRequest` contains category, title, and description. `UpdateEquipmentRequest` adds an optional version. `EquipmentQueryRequest` binds browse controls. `EquipmentResponse`, `EquipmentPagedResponse` and `CategoryResponse` are returned to clients. Entities stay within the backend.

The Application service calls the same domain methods after validating the caller and category.

```csharp
var listing = new Equipment(ownerId: 7, categoryId: 3,
    title: "Scientific calculator", description: "Includes a protective case.");

listing.UpdateDetails("Scientific calculator with case", "Includes batteries.", categoryId: 3);
```

## 3. Access and lifecycle rules

- JWT validation checks signature, issuer, audience, expiration, account state, email verification and security stamp. The controllers require the `Student` role. `EquipmentService` additionally checks the current database user and role.
- Students may read any visible listing by ID. Browse excludes the caller's own listings. Personal listings include only the caller's visible rows. All three hide removed listings and listings whose owners are suspended or deleted.
- MVC validates bound DTOs before calling the action. The service trims title and description, rejects blank text and invalid lengths, and checks the category exists. The owner of a new listing comes from the caller identity.
- Update and removal check ownership of the visible listing. They reject `OnLoan` equipment and `Approved` or `HandedOver` borrowing requests. Update changes category, title, description and the update timestamp.
- Soft removal records `IsRemoved`, `RemovedByUserId`, `RemovedAt`, `RemovalReason` and `UpdatedAt`. Images and borrowing history remain associated with the retained equipment row.
- The optional PUT version detects changes since the client read the listing. EF Core uses the tracked SQL Server row version for both update and delete, mapping a conflicting save to HTTP 409. The update body carries the version. DELETE uses the tracked version from its own read.

## 4. Browse behavior

The repository filters visible equipment in SQL Server, counts that filtered query, sorts, and fetches a page. The trimmed search term matches a substring in title or description using the database collation. Category and availability are equality filters. Newest sorts by creation time and ID descending, oldest by both ascending, and title by title and ID ascending. Read queries load category and image navigation data with no tracking. Personal listings use newest-first order and return the complete visible list. Category initialization is described in [Category seeding](../database/CATEGORY_SEEDING.md).

## 5. Execution flow

```mermaid
sequenceDiagram
    participant C as Student client
    participant A as ASP.NET Core pipeline and controller
    participant S as Application service
    participant R as EF Core repository and Unit of Work
    participant D as SQL Server
    C->>A: HTTP request with Bearer token
    A->>D: Resolve account and validate security stamp
    A->>A: Enforce Student role and bind inputs
    A->>S: Call service with request cancellation
    S->>R: Query visible records or lookup categories
    R->>D: Execute EF Core queries
    D-->>R: Records and versions
    opt Listing write
        S->>S: Check rules and apply domain mutation
        S->>R: SaveChangesAsync
        R->>D: Persist listing
    end
    S-->>A: Response DTO or write completion
    A-->>C: HTTP response
```

Authentication and authorization produce 401 or 403 before the action. MVC binding and annotation errors use validation problem details. The global exception middleware converts application exceptions and EF Core concurrency failures into status codes and an error envelope. See the [error reference](EQUIPMENT_API_REFERENCE.md#error-responses).

## 6. Implementation gaps

The [PRD](../PRD.md) is empty. Operation labels come from the equipment implementation brief. The [image policy](../database/decisions/ADR-006-EQUIPMENT-IMAGE-POLICY.md) calls for one to four images during creation. The current JSON create contract has no image input, so new listings can have an empty image array. Upload, reordering and deletion endpoints and a storage contract are pending.

The domain supports a separate admin removal method. The equipment HTTP controller is Student-only and exposes owner removal. Successful owner removal returns HTTP 204 with an empty body. See the [API reference](EQUIPMENT_API_REFERENCE.md).

