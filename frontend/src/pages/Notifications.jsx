import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import { useAuth } from "../context/AuthContext";
import { extractApiError } from "../services/api";
import {
  broadcastNotification,
  getNotificationRecipients,
  getNotifications,
  markAllNotificationsAsRead,
  markNotificationAsRead,
  sendNotification,
} from "../services/notifications";

export default function Notifications() {
  const { isAdmin } = useAuth();

  const [notifications, setNotifications] = useState([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const [unreadOnly, setUnreadOnly] = useState(false);
  const [loading, setLoading] = useState(true);
  const [feedback, setFeedback] = useState({ type: "", text: "" });

  const [recipients, setRecipients] = useState([]);
  const [broadcastMode, setBroadcastMode] = useState(false);
  const [recipientUserId, setRecipientUserId] = useState("");
  const [title, setTitle] = useState("");
  const [message, setMessage] = useState("");
  const [sending, setSending] = useState(false);

  const loadInbox = useCallback(async (onlyUnread) => {
    setLoading(true);
    try {
      const data = await getNotifications({ unreadOnly: onlyUnread });
      setNotifications(Array.isArray(data?.items) ? data.items : []);
      setUnreadCount(data?.unreadCount ?? 0);
    } catch (err) {
      setFeedback({
        type: "error",
        text: extractApiError(err, "Unable to load notifications.").message,
      });
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    let active = true;

    getNotifications({ unreadOnly })
      .then((data) => {
        if (!active) return;
        setNotifications(Array.isArray(data?.items) ? data.items : []);
        setUnreadCount(data?.unreadCount ?? 0);
      })
      .catch((err) => {
        if (!active) return;
        setFeedback({
          type: "error",
          text: extractApiError(err, "Unable to load notifications.").message,
        });
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [unreadOnly]);

  useEffect(() => {
    let active = true;
    getNotificationRecipients()
      .then((list) => {
        if (active) setRecipients(Array.isArray(list) ? list : []);
      })
      .catch(() => {});

    return () => {
      active = false;
    };
  }, []);

  async function handleMarkRead(notificationId) {
    try {
      const updated = await markNotificationAsRead(notificationId);
      setNotifications((prev) =>
        prev
          .map((n) => (n.notificationId === notificationId ? updated : n))
          .filter((n) => (!unreadOnly ? true : !n.isRead))
      );
      setUnreadCount((c) => Math.max(0, c - 1));
    } catch (err) {
      setFeedback({
        type: "error",
        text: extractApiError(err, "Unable to mark notification as read.").message,
      });
    }
  }

  async function handleMarkAllRead() {
    try {
      await markAllNotificationsAsRead();
      setNotifications((prev) =>
        unreadOnly ? [] : prev.map((n) => ({ ...n, isRead: true }))
      );
      setUnreadCount(0);
      setFeedback({ type: "success", text: "All notifications marked as read." });
    } catch (err) {
      setFeedback({
        type: "error",
        text: extractApiError(err, "Unable to mark all notifications as read.").message,
      });
    }
  }

  async function handleSendSubmit(e) {
    e.preventDefault();
    setFeedback({ type: "", text: "" });
    setSending(true);
    try {
      if (isAdmin && broadcastMode) {
        const res = await broadcastNotification({
          title: title.trim(),
          message: message.trim(),
        });
        setFeedback({
          type: "success",
          text: `Broadcast notification delivered to ${res?.deliveredCount ?? 0} user(s).`,
        });
      } else {
        await sendNotification({
          recipientUserId: Number(recipientUserId),
          title: title.trim(),
          message: message.trim(),
        });
        setFeedback({ type: "success", text: "Notification sent." });
      }
      setTitle("");
      setMessage("");
      setRecipientUserId("");
    } catch (err) {
      setFeedback({
        type: "error",
        text: extractApiError(err, "Unable to send notification.").message,
      });
    } finally {
      setSending(false);
    }
  }

  return (
    <div className="app-shell">
      <AppNavbar />
      <main className="page-container">
        <div className="page-header">
          <div>
            <h1>Notifications</h1>
            <p className="page-subtitle">
              Receive real-time activity alerts and send local messages to Borrowly users.
            </p>
          </div>
          <div className="table-actions">
            <button
              type="button"
              className="btn-outline"
              onClick={() => loadInbox(unreadOnly)}
              disabled={loading}
            >
              Refresh
            </button>
            <button
              type="button"
              className="btn-primary"
              onClick={handleMarkAllRead}
              disabled={unreadCount === 0}
            >
              Mark All Read ({unreadCount})
            </button>
          </div>
        </div>

        {feedback.text && (
          <div className={`alert-banner ${feedback.type === "error" ? "alert-error" : "alert-success"}`}>
            <span>{feedback.text}</span>
            <button
              type="button"
              className="alert-dismiss"
              onClick={() => setFeedback({ type: "", text: "" })}
              aria-label="Dismiss message"
            >
              ✕
            </button>
          </div>
        )}

        <div className="notifications-grid">
          <section className="panel-card" aria-label="Notification inbox">
            <div className="toolbar">
              <h2>Inbox</h2>
              <div className="table-actions">
                <button
                  type="button"
                  className={!unreadOnly ? "btn-primary" : "btn-outline"}
                  onClick={() => {
                    if (unreadOnly) setLoading(true);
                    setUnreadOnly(false);
                  }}
                >
                  All
                </button>
                <button
                  type="button"
                  className={unreadOnly ? "btn-primary" : "btn-outline"}
                  onClick={() => {
                    if (!unreadOnly) setLoading(true);
                    setUnreadOnly(true);
                  }}
                >
                  Unread ({unreadCount})
                </button>
              </div>
            </div>

            {loading ? (
              <p role="status">Loading notifications...</p>
            ) : notifications.length === 0 ? (
              <p className="muted-text">
                {unreadOnly ? "You have no unread notifications." : "No notifications yet."}
              </p>
            ) : (
              <ul className="notification-list">
                {notifications.map((n) => (
                  <li
                    key={n.notificationId}
                    className={`notification-item ${n.isRead ? "read" : "unread"}`}
                  >
                    <div className="notification-item-header">
                      <div>
                        <span className="status-badge status-active">{n.type}</span>
                        <strong>{n.title}</strong>
                      </div>
                      <small className="muted-text">
                        {new Date(n.createdAt).toLocaleString()}
                      </small>
                    </div>
                    <p className="notification-message">{n.message}</p>
                    <div className="notification-item-footer">
                      <small className="muted-text">From: {n.senderName}</small>
                      <div className="table-actions">
                        {n.relatedEntityType === "BorrowingRequest" && !isAdmin && (
                          <Link to="/borrowing/outgoing" className="action-btn">
                            View Requests
                          </Link>
                        )}
                        {!n.isRead && (
                          <button
                            type="button"
                            className="action-btn"
                            onClick={() => handleMarkRead(n.notificationId)}
                          >
                            Mark as read
                          </button>
                        )}
                      </div>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section className="panel-card" aria-label="Send notification">
            <h2>Send Notification</h2>
            <form className="panel-form" onSubmit={handleSendSubmit}>
              {isAdmin && (
                <label className="checkbox-inline">
                  <input
                    type="checkbox"
                    checked={broadcastMode}
                    onChange={(e) => setBroadcastMode(e.target.checked)}
                  />
                  Broadcast to all active users
                </label>
              )}

              {!broadcastMode && (
                <div className="form-field">
                  <label htmlFor="notification-recipient">Recipient</label>
                  <select
                    id="notification-recipient"
                    required
                    value={recipientUserId}
                    onChange={(e) => setRecipientUserId(e.target.value)}
                  >
                    <option value="">Select a user...</option>
                    {recipients.map((r) => (
                      <option key={r.userId} value={r.userId}>
                        {r.fullName} ({r.email}) — {r.role}
                      </option>
                    ))}
                  </select>
                </div>
              )}

              <div className="form-field">
                <label htmlFor="notification-title">Title</label>
                <input
                  id="notification-title"
                  type="text"
                  required
                  maxLength={150}
                  placeholder="Notification subject..."
                  value={title}
                  onChange={(e) => setTitle(e.target.value)}
                />
              </div>

              <div className="form-field">
                <label htmlFor="notification-message">Message</label>
                <textarea
                  id="notification-message"
                  rows={4}
                  required
                  maxLength={1000}
                  placeholder="Write your notification message..."
                  value={message}
                  onChange={(e) => setMessage(e.target.value)}
                />
              </div>

              <button
                type="submit"
                className="btn-primary"
                disabled={
                  sending ||
                  !title.trim() ||
                  !message.trim() ||
                  (!broadcastMode && !recipientUserId)
                }
              >
                {sending
                  ? "Sending..."
                  : broadcastMode
                    ? "Send Broadcast"
                    : "Send Notification"}
              </button>
            </form>
          </section>
        </div>
      </main>
    </div>
  );
}
