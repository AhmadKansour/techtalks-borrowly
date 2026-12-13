# Borrowly - Final Verification Report

## 1. Document Control

| Field | Value |
| --- | --- |
| Project | Borrowly |
| Jira Task | BOR-176 |
| Version | 1.1 |
| Date | December 13, 2026 |
| Status | Draft - Pending Final Acceptance |
| Implementation Baseline | 1fce383 |
| Latest Verified Correction | c46224d |
| Documentation Baseline | 3407590 |

## 2. Purpose

This report records completed verification activities,
known limitations, outstanding checks and final acceptance
requirements for the Borrowly project.

## 3. Automated Verification

| Verification | Result |
| --- | --- |
| Backend full test suite | 302 passed, 0 failed |
| Targeted backend regression tests | 10 passed, 0 failed |
| Frontend automated tests | 178 passed, 0 failed |
| Notification navigation regression tests | 12 passed, 0 failed |
| Frontend ESLint | Passed |
| Frontend production build | Passed |
| Backend Release build | Passed |
| Existing backend analyzer warnings | 2 |

The targeted regression run includes five existing tests
and five newly added tests.

The full backend suite must be rerun after all remaining
Sprint 4 corrections are integrated.

## 4. Manual Verification

| Verification Area | Result |
| --- | --- |
| Sprint 3 borrowing lifecycle | 90/90 passed |
| Real-time notification checks | 7/7 passed |
| Chat and authorization checks | 10/10 passed |
| Real-time runtime checks | 13/13 passed |
| Docker frontend-backend communication | 6/6 passed |
| Docker borrowing workflow and persistence | 23/23 passed |
| Docker notification navigation checks | 8/8 passed |
| Final responsive UI acceptance | Pending |
| Final integrated regression testing | Pending |

The results represent separate verification checkpoints
and must not be interpreted as one final acceptance run.

## 5. PR #17 Integration

PR #17 was merged into main at commit 1fce383.

The integration includes:

- Database-backed notifications.
- Real-time notification synchronization.
- Persistent borrowing chat.
- Administrator chat moderation.
- Improved chat authorization.
- Real-time connection revocation.
- Messaging rate limits.
- Chat concurrency protection.

### Correction Commits

| Commit | Description |
| --- | --- |
| 5a52a6b | Real-time notifications and read synchronization |
| 132fdc7 | Chat authorization and connection reliability |
| 297b0d5 | Session revocation, concurrency and rate limits |
| c46224d | Correct borrowing notification navigation (delivery branch, pending merge) |

## 6. Security Verification

Verified controls include:

- Participant-only borrowing chat access.
- Administrator access to reported conversations.
- Restricted account access.
- Real-time session revocation.
- Rejection of stale-token reconnection after suspension.
- Messaging rate-limit enforcement.
- Rate-limit recovery and user isolation.
- Concurrent first-message handling.

Final application-wide security assessment remains pending.

The current messaging rate limiter and concurrency locks
operate within a single API instance. Distributed enforcement
has not been verified.

## 7. Docker Runtime Verification

| Verification | Status |
| --- | --- |
| Docker Engine availability | Passed |
| Docker Compose configuration | Passed |
| Standard frontend image build | Blocked by network |
| Standard backend image build | Not completed |
| Dedicated migration image and container | Not verified |
| Offline frontend and backend image preparation | Passed |
| SQL Server, backend and frontend startup | Passed using offline override |
| Database migrations | 8/8 applied using host EF Core CLI |
| Default category seeding | 10/10 verified |
| Application database tables | 12 verified |
| Frontend-backend communication | 6/6 passed |
| Borrowing workflow and persistence | 23/23 passed |
| Container recreation | Passed |
| Database persistence after recreation | Passed |
| Notification navigation regression | 12/12 automated tests passed |
| Notification navigation runtime verification | 8/8 manual checks passed |

### Runtime Correction

Commit c46224d corrects borrowing notification navigation.

The notification page resolves the related borrowing request
against the authenticated user's incoming and outgoing requests.

Owners are directed to incoming requests and borrowers to
outgoing requests. Unresolved request links are hidden rather
than redirecting users incorrectly.

The correction was verified through frontend tests, lint,
production build and manual Docker runtime checks.

### Remaining Blockers and Limitations

- Standard Docker builds encountered network timeouts and
  npm ECONNRESET errors.
- Runtime verification reused locally available images and
  dependencies instead of performing a clean image build.
- Database migrations were applied using the host EF Core CLI,
  not the dedicated migration container.
- Docker Google OAuth and actual SMTP email delivery were
  not verified during this runtime checkpoint.
- Development-only test accounts were used.
- ASP.NET Core Data Protection keys were not configured
  for persistent, encrypted production storage.
- Production deployment remains unverified.

See [Docker Runtime Verification](DOCKER_RUNTIME_VERIFICATION.md)
for detailed procedures and results.

## 8. Scope and Known Limitations

- Complete equipment image management remains outstanding.
- The original ER image is retained in the TDD and does not
  represent all newer authentication and messaging entities.
- Chat was implemented beyond the original MVP scope.
- Formal confirmation of the final scope remains pending.
- Google OAuth is marked Done under BOR-160, but supporting
  evidence must be reviewed before final acceptance.
- Production deployment has not been verified.
- Final GitHub CI results require confirmation.

## 9. Final Acceptance Checklist

- [ ] Remaining Sprint 4 corrections integrated.
- [ ] Full backend automated test suite passed.
- [ ] Full frontend automated test suite passed.
- [ ] Frontend lint and production build passed.
- [ ] Final manual borrowing workflow verified.
- [ ] Final equipment and responsive UI acceptance completed.
- [ ] Final security assessment completed.
- [ ] Google OAuth evidence confirmed.
- [x] Offline Docker runtime verification completed.
- [ ] Standard clean Docker build and dedicated migration container verified.
- [x] Database persistence verified.
- [ ] PRD and TDD reviewed against final implementation.
- [ ] Final README and verification evidence updated.
- [ ] Final project scope confirmed.
- [ ] Required GitHub CI checks passed.

## 10. Conclusion

The verified implementation demonstrates the core borrowing
workflow and additional notification and chat capabilities.

Final project acceptance remains pending until outstanding
verification activities and scope decisions are completed.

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
