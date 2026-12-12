# Borrowly Real-Time Borrowing Chat & Moderation

Borrowly provides real-time WebSocket chat between the **Borrower** and **Equipment Owner** on any borrowing request, backed by SQL Server persistence and privacy-preserving administrator moderation.

---

## 1. Real-Time WebSocket Architecture

- **SignalR Hub:** `/hubs/chat` (`ChatHub.cs`), authenticated with JWT Bearer tokens (`?access_token=...`).
- **Persistence:** `BORROWING_CHAT` (`BorrowingChat`) and `CHAT_MESSAGE` (`ChatMessage`) via the `AddBorrowingChat` EF Core migration.
- **Participant Access:** Only the **Borrower** and **Equipment Owner** of a `BorrowingRequest` can read/send messages or join the `borrowing-chat-{requestId}` WebSocket group.
- **Automatic Notifications:** Each sent message creates a local `DirectMessage` notification for the other participant.

---

## 2. Privacy-Preserving Admin Moderation

Administrators **cannot** view private borrowing chats by default (`403 CHAT_REVIEW_NOT_REQUESTED`).

1. **Request Admin Review:** Either participant can click **Request Admin Review** (`POST /api/v1/borrowing-requests/{requestId}/chat/report`) with a reason. Active administrators are notified.
2. **View Flagged Chats:** In `AdminDashboard.jsx` → **Chat Moderation** tab (`GET /api/admin/chats` and `GET /api/admin/chats/{requestId}`), administrators see only chats flagged for review.
3. **Stop (Block) Chat:** `POST /api/admin/chats/{requestId}/block` stops further messaging (`409 CHAT_BLOCKED`) and notifies both participants in real time via WebSocket (`ChatBlocked`).
4. **Delete Chat:** `DELETE /api/admin/chats/{requestId}` deletes chat messages, marks the chat deleted, notifies both participants, and broadcasts `ChatDeleted`.
