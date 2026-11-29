# Borrowly Category Seeding

Borrowly supplies default categories so listing forms can load an initialized catalog and submit actual database category IDs. The [PRD](../PRD.md) is empty. The list below comes from the implementation brief.

## 1. Defaults

| | |
| --- | --- |
| Electronics | Books |
| Engineering Tools | Laboratory Equipment |
| Sports Equipment | Calculators |
| Computer Accessories | Photography Equipment |
| Drawing Tools | Other |

## 2. Initialization

[Infrastructure DI](../../backend/Borrowly.Infrastructure/DependencyInjection/DependencyInjection.cs) configures SQL Server and registers EF Core `UseSeeding` and `UseAsyncSeeding`. The synchronous callback supports EF tooling and the async callback supports asynchronous database migration operations. Both call [DatabaseSeeder](../../backend/Borrowly.Infrastructure/Persistence/DatabaseSeeder.cs) and run inside EF Core's migration-lock mechanism during migration, including runs with no pending migrations.

Database initialization is performed explicitly through EF Core tooling or the Docker migration service. The API does not automatically migrate the database on startup. Development test-user seeding has separate environment and configuration gates. The Docker `migrate` service runs `dotnet ef database update` through its [entry point](../../docker/migrations.Dockerfile).

The seeder reads existing names, builds a case-insensitive set using `StringComparer.OrdinalIgnoreCase`, and adds a `Category` entity only for each missing default. A partial catalog is filled in, a complete catalog gains no rows on repeat runs, and custom categories are preserved. SQL Server generates IDs. The unique index on `CATEGORY.Name` enforces the database's uniqueness rule, and the equipment foreign key retains existing relationships. See [CategoryConfiguration](../../backend/Borrowly.Infrastructure/Persistence/Configurations/CategoryConfiguration.cs) and [database design](DATABASE_DESIGN.md#52-category).

## 3. Run and verify

From the repository root, use the configured local environment described in [Database Setup](DATABASE_SETUP.md).

```powershell
docker compose up -d db
docker compose run --build --rm migrate
```

In SSMS or a SQL Server query editor, select the application's database and run:

```sql
SELECT CategoryId, Name
FROM dbo.CATEGORY
ORDER BY Name;

SELECT Name, COUNT(*) AS Occurrences
FROM dbo.CATEGORY
GROUP BY Name
HAVING COUNT(*) > 1;
```

The first query should show the ten defaults alongside any custom rows. The second should return zero rows. To verify idempotency, record the IDs, rerun the migration service, and compare the results. For a partial-catalog test, use an isolated test database with an unused default missing and a custom category present. Keep the shared database intact.

Through the API, authorize in Swagger as an active verified Student and execute `GET /api/v1/categories`. Expect HTTP 200 and an alphabetically ordered array of objects with `categoryId` and `name`. Use those IDs in equipment forms. See the [API reference](../backend/EQUIPMENT_API_REFERENCE.md).

## 4. Add a default

Add the approved name to `DefaultCategories` in `DatabaseSeeder`. Follow the category entity's nonblank, trimmed, 60-character name limit. Check for an existing equivalent name under the database collation and leave existing IDs intact. A renamed entry in the source list is treated as a new default, so coordinate deliberate renames separately. A list-only addition requires no schema migration. Verify a first initialization, a partial catalog, and a repeat run.

