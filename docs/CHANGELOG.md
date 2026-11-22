
# Borrowly — Project Changelog

**Project:** Borrowly  
**Original Author:** Mohamed Hammoud  
**Created Date:** 2026-11-19  
**Last Updated:** 2026-11-22

This file provides a chronological index of Borrowly development milestones.

Each major milestone has a separate changelog document containing its implementation details, completed work, limitations, and next steps.

---

## Development History

| Version | Date | Milestone | Status | Documentation |
| --- | --- | --- | --- | --- |
| 1.0 | 2026-11-19 | Domain Foundation | Completed (previously reported) | [CHANGELOG_V1.md](changes/CHANGELOG_V1.md) |
| 2.0 | 2026-11-20 | Database Foundation | Implemented — verification pending | [CHANGELOG_V2.md](changes/CHANGELOG_V2.md) |

### Version 1.0 — Domain Foundation

The initial domain foundation introduced Borrowly's core entities and business rules.

The milestone was previously recorded as completed.

Any business-rule corrections identified during PR review must be reflected in the domain tests and relevant documentation.

### Version 2.0 — Database Foundation

The database foundation work introduced:

- Entity Framework Core persistence.
- SQL Server database configurations.
- Initial EF Core migration.
- Primary and foreign-key relationships.
- Database constraints and indexes.
- RowVersion concurrency support.
- Equipment soft-deletion persistence.
- Infrastructure integration tests.
- Docker-based database and backend configuration.
- Database setup and testing documentation.

**Current status:** Implementation submitted in PR #3. Final approval is pending resolution of identified issues and successful verification of builds, migrations, and tests.

This milestone must not be marked Completed until the acceptance criteria have been verified.

---

## Versioning Policy

- Each major development milestone receives its own changelog file.
- Changelog records must include author and date.
- Completed work must be distinguished from planned or unverified work.
- Known limitations must be recorded.
- Changes to database design must also be reflected in the relevant database documentation and Architecture Decision Records (ADRs).
- A milestone must not be marked Completed until its acceptance criteria have been verified.
- A submitted pull request does not automatically mean the milestone has been approved or merged.

---

## Documentation Structure

```text
docs/
├── CHANGELOG.md
├── changes/
│   ├── CHANGELOG_V1.md
│   └── CHANGELOG_V2.md
└── database/
    ├── README.md
    ├── DATABASE_DESIGN.md
    ├── DATABASE_SETUP.md
    ├── DATABASE_TESTING.md
    ├── ER_MODEL.png
    └── decisions/
        ├── ADR-001.md
        ├── ADR-002.md
        ├── ADR-003.md
        ├── ADR-004.md
        ├── ADR-005.md
        └── ADR-006.md
```

---

## Current Review Status

**Pull Request:** PR #3 — Database Design and Implementation

**Status:** Under review

Outstanding verification includes:

- Domain business-rule consistency.
- Database constraints and double-booking prevention.
- EF Core migration execution.
- Domain and Infrastructure test execution.
- Docker Compose startup.
- CI workflow verification.
- Resolution of merge conflicts.

Once these checks pass and PR #3 is merged, Version 2.0 can be updated to Completed.

---

**End of Project Changelog**
