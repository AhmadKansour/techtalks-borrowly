# Borrowly - Docker Runtime Verification

## 1. Document Control

| Field | Value |
| --- | --- |
| Project | Borrowly |
| Jira | BOR-165, BOR-166, BOR-167, BOR-168, BOR-169, BOR-170 |
| Version | 1.0 |
| Date | December 13, 2026 |
| Verified correction | c46224d |
| Status | Offline runtime verified; clean-build acceptance outstanding |

## 2. Standard Docker Deployment

### Prerequisites

- Docker Desktop with Linux containers.
- Docker Compose.
- Network access to container registries, npm and NuGet.
- Configured .env file based on .env.example.
- Available ports 1433, 8080 and 5173.

Never commit credentials, JWT secrets or SMTP passwords.

### Startup Commands

    docker compose config --quiet
    docker compose up --build -d
    docker compose ps
    docker compose logs migrate
    docker compose logs backend

The standard configuration is designed to start SQL Server,
apply database migrations and then start the backend and frontend.

### Service Addresses

| Service | Address |
| --- | --- |
| Frontend | http://localhost:5173 |
| Backend | http://localhost:8080 |
| Database health | http://localhost:8080/api/database-health |
| SQL Server | localhost:1433 |

### Health Verification

    docker compose ps
    curl.exe http://localhost:8080/api/database-health
    curl.exe -s -o NUL -w "%{http_code}" http://localhost:5173

Expected results:

- SQL Server container is healthy.
- Backend and frontend containers are running.
- Database health reports Connected and BorrowlyDb.
- Frontend returns HTTP 200.

## 3. Network Blocker

Standard Docker builds encountered slow downloads,
network timeouts and npm ECONNRESET errors.

Frontend dependency installation did not complete.
Standard backend and migration builds were not completed.

These failures do not establish an application compilation defect.

## 4. Offline Runtime Verification

An alternative development-only procedure was used to
continue runtime verification without repeating downloads.

The procedure reused existing container images, cached
npm packages and locally restored .NET dependencies.

### 4.1 Backend Preparation

The current backend was published locally:

    dotnet publish backend/Borrowly.Api/Borrowly.Api.csproj --configuration Release --no-restore --output "$env:TEMP\BorrowlyDockerPublish" /p:UseAppHost=false

Published files were copied into a container created from
the existing backend image and committed locally as:

    borrowly-backend-offline:latest

### 4.2 Frontend Preparation

The existing frontend image and local npm cache were reused.

The missing SignalR dependency was installed offline.
Current frontend source files were copied into the image.
Frontend build, lint and automated tests were executed.

The resulting runtime image was tagged:

    borrowly-frontend-current:latest

The notification navigation correction was subsequently
copied into this image and verified without network access.

These images are local verification artifacts, not published
deployment images or clean reproducible builds.

Existing image contents were reused, and npm install was
used instead of a fresh npm ci installation.
Exact lockfile and clean-image reproducibility remain unverified.

### 4.3 Database Initialization

SQL Server was started using the existing local image:

    docker compose up -d --no-build --pull never db
    docker compose ps

After SQL Server became healthy, migrations were applied
using the locally installed EF Core CLI.

    $password = (docker compose exec -T db printenv MSSQL_SA_PASSWORD).Trim()
    $connection = "Server=127.0.0.1,1433;Database=BorrowlyDb;User Id=sa;Password=$password;Encrypt=True;TrustServerCertificate=True;"

    try {
        dotnet ef database update --project backend/Borrowly.Infrastructure/Borrowly.Infrastructure.csproj --startup-project backend/Borrowly.Api/Borrowly.Api.csproj --configuration Release --no-build --connection "$connection"

        if ($LASTEXITCODE -ne 0) {
            throw "Database migration failed."
        }
    }
    finally {
        Remove-Variable password,connection -ErrorAction SilentlyContinue
    }

This alternative requires locally restored and built Release
projects and an available EF Core CLI.

The explicit connection targets the Docker database rather
than the local SQL Server Express database.

### 4.4 Temporary Compose Override

The following override was stored outside the repository
in the Windows temporary directory:

    services:
      backend:
        image: borrowly-backend-offline:latest
        pull_policy: never
        depends_on: !override
          db:
            condition: service_healthy
        environment:
          Database__SeedTestUsers: "true"
      frontend:
        image: borrowly-frontend-current:latest
        pull_policy: never
        entrypoint: []
        command: ["npm", "run", "dev", "--", "--host", "0.0.0.0"]

This override is for local development verification only.

It assumes both offline images have already been prepared
and database migrations have been applied successfully.

Startup command:

    $override = "$env:TEMP\borrowly-offline.override.yml"
    docker compose -f docker-compose.yml -f $override up -d --no-build --pull never db backend frontend

The dedicated migration container was bypassed because
migrations were applied from the host.

## 5. Database Verification

| Verification | Result |
| --- | --- |
| Database | BorrowlyDb |
| Applied migrations | 8 |
| Seeded categories | 10 |
| Application tables | 12 |
| Frontend-backend communication | 6/6 passed |

The borrowing workflow was completed using separate owner
and borrower development accounts.

The borrower test account was manually email-verified in
the test database. This does not verify actual SMTP delivery.

## 6. Borrowing Workflow and Persistence

| Verification area | Result |
| --- | --- |
| Equipment listing | 4/4 passed |
| Borrowing request | 6/6 passed |
| Handover confirmation | 4/4 passed |
| Return confirmation | 4/4 passed |
| Database persistence | 5/5 passed |
| Total | 23/23 passed |

All three runtime containers were recreated without deleting
the database volume.

Before and after database queries confirmed preservation of:

- Arduino Kit - Docker Test equipment listing.
- Equipment availability status: Available.
- Borrowing request status: Returned.
- Handover confirmation timestamps.
- Return confirmation timestamps.
- Three development users by count.
- Ten equipment categories by count.

Both student accounts could log in and access existing
borrowing records after container recreation.

## 7. Runtime Notification Correction

Commit: c46224d

The notification page previously redirected all borrowing
notifications to outgoing requests.

The correction resolves each related borrowing request
against the authenticated user's incoming and outgoing lists.

| Verification | Result |
| --- | --- |
| New automated regression tests | 12/12 passed |
| Full frontend automated suite | 178/178 passed |
| Frontend lint | Passed |
| Frontend production build | Passed |
| Manual Docker navigation checks | 8/8 passed |

Only the frontend container needed recreation for the correction.

The correction remains on the final delivery branch
until merged into main.

## 8. Data Preservation and Shutdown

Normal shutdown preserves the database volume:

    docker compose down

For the offline environment, use the same Compose files
and override used during startup.

Do not use docker compose down -v unless database deletion
is explicitly intended.

Do not prune cached images while they are required for
offline verification.

## 9. Known Limitations

- Standard clean Docker Compose build remains unverified.
- Dedicated migration image and container remain unverified.
- Offline images are not reproducible release artifacts.
- Development test accounts must not be used in production.
- Actual SMTP delivery was not verified in Docker.
- Google OAuth was disabled in the verified Docker environment.
- Data Protection key persistence and encryption require production configuration.
- Production deployment has not been verified.
- Final integrated regression testing remains pending.

## 10. Jira Verification Summary

| Task | Verification result |
| --- | --- |
| BOR-166 | Offline startup passed; clean build outstanding |
| BOR-167 | Passed - 6/6 checks |
| BOR-168 | Migration and seeding passed using host EF |
| BOR-169 | Passed - 23/23 checks |
| BOR-170 | Runtime correction verified and deployment instructions documented |

The offline runtime checkpoint demonstrates that the core
Borrowly application operates inside Docker and preserves
database records across container recreation.

Full standard Docker deployment acceptance remains subject
to successful clean image builds and dedicated migration
container verification.
## Final Docker Verification Addendum

### Verification Date: 13 December 2026

### Standard Docker Compose Runtime

The original Docker Compose configuration was successfully
started using locally prepared images.

- SQL Server: Running and healthy.
- Migration container: Completed with exit code 0.
- Backend: Running on port 8080.
- Frontend: Running on port 5173.
- Migration dependency and startup sequence: Passed.
- Database health endpoint: Connected to BorrowlyDb.
- Authentication providers endpoint: Responding successfully.
- Frontend HTTP response: 200.
- Existing SQL Server volume preserved.

### Dedicated Database Migration Verification

A dedicated Linux migration container successfully migrated
a separate fresh SQL Server verification database.

- Applied migrations: 8.
- Seeded categories: 10.
- Application tables: 12.
- Migration exit code: 0.
- Existing BorrowlyDb preserved.

### Clean Frontend Verification

Fresh frontend source was copied into an isolated Linux
container without existing node_modules or build artifacts.

- npm ci --offline: Passed.
- Installed packages: 252.
- Production build: Passed.
- ESLint: Passed.
- Test files: 15/15 passed.
- Tests: 178/178 passed.

### Clean Backend Verification

Fresh backend source was copied into an isolated Linux
container without existing bin or obj directories.

- .NET SDK: 10.0.404.
- EF Core CLI: 10.0.14.
- NuGet restoration: 8 projects restored.
- Release build: Passed.
- Compilation errors: 0.
- Compilation warnings: 2 existing xUnit2031 warnings.
- Release build duration: 13.19 seconds.
- Linux backend publish: Passed.
- Published DLL, dependency and runtime files: Verified.

### Complete Automated Regression Results

| Test Project | Passed | Failed | Skipped |
|---|---:|---:|---:|
| Domain | 146 | 0 | 0 |
| Application | 10 | 0 | 0 |
| Infrastructure | 15 | 0 | 0 |
| API Integration | 136 | 0 | 0 |
| Frontend | 178 | 0 | 0 |
| Total | 485 | 0 | 0 |

All backend and frontend automated tests passed inside
Linux Docker containers.

### Manual Runtime Acceptance

- Borrowing workflow and persistence: 23/23 passed.
- Notification navigation regression: 8/8 passed.
- Container health and frontend-backend communication:
  6/6 passed.

### Verification Limitations

- Original Dockerfile builds were attempted but interrupted
  by external registry connectivity and dependency
  download failures.
- Essential build operations were subsequently verified
  using cached dependencies and fresh source files.
- Standard Docker Compose orchestration was verified using
  locally prepared images.
- Independent builds of the original unmodified Dockerfiles
  remain unverified.
- NuGet auditing was disabled during offline restoration.
- Google OAuth was disabled in this Docker configuration.
- ASP.NET Data Protection keys are not configured for
  persistent encrypted storage in this development setup.

### Final Conclusion

Docker runtime acceptance, database migration, category
seeding, application connectivity, borrowing workflow,
database persistence, clean frontend installation,
Linux backend publishing and automated regression testing
were successfully verified.

The independent original Dockerfile build remains an
explicit verification exception.

## Independent Docker Build Verification - Final Resolution

Date: 13 December 2026

The previously documented independent Dockerfile build
verification exception has been resolved through GitHub Actions.

Evidence:

- Docker Compose CI #80 on main, commit 1fce383: Passed.
- Original backend, frontend and migration Dockerfiles:
  All three images successfully built.
- Pull request #18, delivery commit 5e90355:
  All three CI checks passed.
- Backend Build and Test: Passed.
- Frontend Lint and Build: Passed.
- Docker Compose Validate and Build: Passed.
- Merge conflicts: None.

Pull request:
https://github.com/AhmadKansour/techtalks-borrowly/pull/18

Combined with successful local Docker runtime verification,
485 passing automated tests and 37 passing manual Docker
acceptance checks, the Docker build and runtime verification
requirements have been satisfied.

The original local online build remains unverified due to
registry connectivity issues, but independent CI builds
have successfully verified the original Dockerfiles.

Dependency vulnerability warnings identified in CI remain
subject to assessment under BOR-155.

BOR-166 and BOR-165 are ready for closure.
