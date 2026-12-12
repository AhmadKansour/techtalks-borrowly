# Borrowly - Final MVP Scope Assessment

## Assessment Information

- Jira: BOR-172
- Parent Story: BOR-171
- Assessment Date: 2026-12-12
- Baseline Commit: 1fce383
- Status: Scope reviewed; final acceptance pending

## 1. Original MVP Scope

Borrowly is a student equipment-sharing platform designed
to allow students to lend and borrow equipment.

The core implemented scope includes:

- User registration and email verification
- Authentication and account management
- Equipment browsing and filtering
- Equipment listing creation, editing and removal
- Borrowing request submission
- Owner approval and rejection
- Borrower cancellation
- Double-booking prevention
- Dual-party handover confirmation
- Dual-party return confirmation
- Return dispute reporting
- Administrator dispute resolution
- Equipment availability management

Final integrated acceptance remains pending.

## 2. Additional Implemented Features

The following capabilities have been implemented:

- Google OAuth authentication
- Password recovery
- JWT session management
- In-app notifications
- Real-time notification updates
- Real-time borrowing chat
- Administrator chat moderation
- Messaging rate limiting
- Real-time session revocation

PR #17 introduced notifications, chat and associated
security improvements.

Chat was outside the originally documented MVP scope.
Its implementation does not establish formal scope approval.

## 3. Equipment Image Management

ADR-006 is an accepted architectural decision.

Its requirements include:

- Minimum one image per equipment listing
- Maximum four images per equipment listing
- Images required during equipment creation
- No draft equipment listings
- Image files stored outside SQL Server
- Image references and metadata stored in SQL Server
- Transactional and concurrency-safe image count enforcement

### Current Implementation

The EquipmentImage data model supports:

- ImageId
- EquipmentId
- ImageUrl
- DisplayOrder
- UploadedAt

Equipment responses expose ordered image URLs.

The current equipment creation contract does not support
image input. The reviewed equipment controller does not
expose image management endpoints.

### Outstanding Gaps

- Image upload functionality
- Image deletion functionality
- Image reordering functionality
- External storage implementation and contract
- Minimum and maximum image count enforcement
- Transactional consistency between storage and database
- End-to-end image management acceptance testing

These gaps must be resolved or formally accepted as
scope exceptions before final project acceptance.

Implementation ownership remains to be confirmed.

## 4. Excluded Original MVP Features

- Payments
- Delivery services
- Reviews and ratings
- Native mobile applications

Chat was originally excluded but has since been implemented.

## 5. Remaining Sprint 4 Dependencies

- BOR-144: Backend concurrency hardening
- BOR-149: Equipment and responsive UI acceptance
- BOR-155: Security and API gap assessment
- BOR-160: Google OAuth verification (marked Done)
- BOR-165: Full Docker runtime verification
- BOR-171: Final project acceptance and delivery

PR #17 has been merged into main.

Remaining corrections and final integrated regression
testing must be completed before final acceptance.

## 6. Documentation Gaps

The following files were empty at the assessment baseline:

- docs/PRD.md
- docs/TDD.md

Both documents must be completed under BOR-175.

The README, verification evidence, demonstration,
Sprint 4 report and final project report must also
be finalized before submission.

## 7. Acceptance Decision

The implemented MVP scope and equipment image requirements
have been reviewed against the available documentation
and targeted source inspection.

This assessment does not constitute final project
acceptance or production deployment approval.

Final acceptance remains dependent on outstanding
requirements, team corrections, Docker verification,
integrated regression testing and documentation.
