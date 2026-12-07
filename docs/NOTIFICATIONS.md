# Borrowly Local Notification System

Borrowly includes a local, database-backed in-app notification system so users automatically receive alerts for every major application operation and can also send direct or administrative notifications inside the app.

---

## 1. Architecture Overview

- **Domain (`Borrowly.Domain`)**
  - `Notification` entity (`NOTIFICATION` table) with `RecipientUserId`, optional `SenderUserId`, `NotificationType`, `Title`, `Message`, optional `RelatedEntityType` / `RelatedEntityId`, `IsRead`, `ReadAt`, and `CreatedAt`.
  - `NotificationType`: `System`, `DirectMessage`, `BorrowingRequested`, `BorrowingApproved`, `BorrowingRejected`, `BorrowingCancelled`, `HandoverConfirmed`, `ReturnConfirmed`, `DisputeOpened`, `DisputeResolved`, `AccountNotice`.
- **Infrastructure (`Borrowly.Infrastructure`)**
  - `NotificationConfiguration` + `AddNotifications` EF Core migration.
  - `NotificationRepository` with indexed queries on `(RecipientUserId, IsRead, CreatedAt)`.
- **Application (`Borrowly.Application`)**
  - `NotificationService` (`INotificationService`) handles inbox retrieval, unread count, mark-as-read / mark-all-as-read, direct user-to-user messaging, admin broadcasts, and internal system triggers (`NotifySystemAsync`).
  - Integrated automatically into `BorrowingService` and `AdminUserService`.

---

## 2. Automatic Operation Triggers

| Operation | Recipient(s) | Type |
| --- | --- | --- |
| Borrowing Request Created | Equipment Owner | `BorrowingRequested` |
| Borrowing Request Approved | Borrower | `BorrowingApproved` |
| Borrowing Request Rejected | Borrower | `BorrowingRejected` |
| Borrowing Request Cancelled | Equipment Owner | `BorrowingCancelled` |
| Handover Confirmed (Partial / Complete) | Counterparty (and both on completion) | `HandoverConfirmed` |
| Return Confirmed (Partial / Complete) | Counterparty (and both on completion) | `ReturnConfirmed` |
| Return Dispute Opened | Counterparty + Active Admins | `DisputeOpened` |
| Dispute Resolved / Return Finalized | Borrower + Equipment Owner | `DisputeResolved` |
| Account Role Updated / Reactivated | Affected User | `AccountNotice` |

---

## 3. REST API Endpoints (`/api/v1/notifications`)

| Method | Endpoint | Access | Description |
| --- | --- | --- | --- |
| `GET` | `/api/v1/notifications?unreadOnly=false&limit=50` | Authenticated | List current user's notifications and unread count |
| `GET` | `/api/v1/notifications/unread-count` | Authenticated | Lightweight unread badge count |
| `GET` | `/api/v1/notifications/recipients?search=` | Authenticated | Active verified users directory for sending messages |
| `POST` | `/api/v1/notifications` | Authenticated | Send a direct notification to another user |
| `POST` | `/api/v1/notifications/broadcast` | Admin only | Broadcast a system notification to all active users |
| `POST` | `/api/v1/notifications/{id}/read` | Authenticated (owner) | Mark one notification as read |
| `POST` | `/api/v1/notifications/read-all` | Authenticated | Mark all unread notifications as read |

---

## 4. Frontend UI

- **Navbar (`AppNavbar.jsx`)**: Displays a notification bell icon with a live unread count badge (polled every 30s and refreshed on navigation).
- **Notifications Page (`/notifications`)**:
  - **Inbox**: Automatically marks unread notifications as read when opened, lets users filter between `All` and `Unread`, and jump to related borrowing requests.
  - **Send Notification**: Select any active user to send a local message, or (for Admins) toggle **Broadcast to all active users**.
