# Borrowly - Final Verification Report

## 1. Document Control

| Field | Value |
| --- | --- |
| Project | Borrowly |
| Jira Task | BOR-176 |
| Version | 1.0 |
| Date | December 12, 2026 |
| Status | Draft - Pending Final Acceptance |
| Implementation Baseline | 1fce383 |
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
| Frontend automated tests | 166 passed, 0 failed |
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
| Frontend image build | Blocked |
| Backend image build | Pending |
| Migration image build | Pending |
| Complete container startup | Pending |
| Database migration and category seeding | Pending |
| Frontend-backend communication | Pending |
| Borrowing workflow inside Docker | Pending |
| Database persistence after restart | Pending |

### Current Blocker

Docker image downloads encountered network timeouts.
Frontend dependency installation failed with npm ECONNRESET.

These failures do not establish an application compilation
defect. Full Docker runtime acceptance has not been completed.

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
- [ ] Docker runtime verification completed.
- [ ] Database persistence verified.
- [ ] PRD and TDD reviewed against final implementation.
- [ ] Final README and verification evidence updated.
- [ ] Final project scope confirmed.
- [ ] Required GitHub CI checks passed.

## 10. Conclusion

The verified implementation demonstrates the core borrowing
workflow and additional notification and chat capabilities.

Final project acceptance remains pending until outstanding
verification activities and scope decisions are completed.
