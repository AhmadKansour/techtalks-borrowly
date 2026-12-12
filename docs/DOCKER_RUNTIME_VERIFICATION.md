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