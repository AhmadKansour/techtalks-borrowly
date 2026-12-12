import { useEffect, useRef, useState } from "react";
import { useAuth } from "../context/AuthContext";
import { extractApiError } from "../services/api";
import {
  createChatConnection,
  getBorrowingChat,
  requestChatAdminReview,
  sendBorrowingChatMessage,
} from "../services/chat";

export default function BorrowingChatModal({ requestId, onClose }) {
  const { user } = useAuth();
  const [chat, setChat] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [messageText, setMessageText] = useState("");
  const [sending, setSending] = useState(false);
  const [wsConnected, setWsConnected] = useState(false);

  const [reportOpen, setReportOpen] = useState(false);
  const [reportReason, setReportReason] = useState("");
  const [reporting, setReporting] = useState(false);

  const connectionRef = useRef(null);
  const messagesEndRef = useRef(null);

  useEffect(() => {
    let active = true;

    getBorrowingChat(requestId)
      .then((data) => {
        if (active) setChat(data);
      })
      .catch((err) => {
        if (active) setError(extractApiError(err, "Unable to load chat.").message);
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    let connection;
    try {
      connection = createChatConnection();
      connectionRef.current = connection;

      connection.on("ReceiveMessage", (incoming) => {
        if (!active) return;
        setChat((prev) => {
          if (!prev) return prev;
          if (prev.messages?.some((m) => m.chatMessageId === incoming.chatMessageId)) {
            return prev;
          }
          return {
            ...prev,
            messages: [...(prev.messages ?? []), incoming],
          };
        });
      });

      connection.on("ChatReviewRequested", (updated) => {
        if (active) setChat(updated);
      });

      connection.on("ChatBlocked", (updated) => {
        if (active) setChat(updated);
      });

      connection.on("ChatDeleted", () => {
        if (!active) return;
        setChat((prev) => (prev ? { ...prev, isBlocked: true, isDeleted: true, messages: [] } : prev));
      });

      connection.onreconnecting?.(() => {
        if (active) setWsConnected(false);
      });

      connection.onclose?.(() => {
        if (active) setWsConnected(false);
      });

      connection.onreconnected?.(async () => {
        if (!active) return;

        try {
          await connection.invoke("JoinBorrowingChat", requestId);

          const updated = await getBorrowingChat(requestId);

          if (active) {
            setChat(updated);
            setWsConnected(true);
          }
        } catch {
          if (active) setWsConnected(false);
        }
      });

      connection
        .start()
        .then(() => connection.invoke("JoinBorrowingChat", requestId))
        .then(() => {
          if (active) setWsConnected(true);
        })
        .catch(() => {
          if (active) setWsConnected(false);
        });
    } catch {
      // Fallback to REST sync when SignalR initialization fails
    }

    return () => {
      active = false;
      if (connection) {
        connection.invoke("LeaveBorrowingChat", requestId).catch(() => {});
        connection.stop().catch(() => {});
      }
    };
  }, [requestId]);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView?.({ behavior: "smooth" });
  }, [chat?.messages?.length]);

  async function handleSend(e) {
    e.preventDefault();
    const trimmed = messageText.trim();
    if (!trimmed || sending || chat?.isBlocked || chat?.isDeleted) return;

    setError("");
    setSending(true);
    try {
      if (wsConnected && connectionRef.current) {
        await connectionRef.current.invoke("SendMessage", requestId, trimmed);
      } else {
        const created = await sendBorrowingChatMessage(requestId, trimmed);
        setChat((prev) => {
          if (!prev) return prev;
          if (prev.messages?.some((m) => m.chatMessageId === created.chatMessageId)) {
            return prev;
          }
          return {
            ...prev,
            messages: [...(prev.messages ?? []), created],
          };
        });
      }
      setMessageText("");
    } catch (err) {
      setError(extractApiError(err, "Unable to send message.").message);
    } finally {
      setSending(false);
    }
  }

  async function handleReportSubmit(e) {
    e.preventDefault();
    if (!reportReason.trim() || reporting) return;

    setError("");
    setReporting(true);
    try {
      const updated = await requestChatAdminReview(requestId, reportReason.trim());
      setChat(updated);
      setReportOpen(false);
      setReportReason("");
    } catch (err) {
      setError(extractApiError(err, "Unable to submit review request.").message);
    } finally {
      setReporting(false);
    }
  }

  return (
    <div className="modal-overlay" onClick={onClose}>
      <div
        className="modal-card chat-modal"
        role="dialog"
        aria-modal="true"
        aria-label="Borrowing chat"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="chat-modal-header">
          <div>
            <h3>{chat ? `Chat â€” ${chat.equipmentTitle}` : `Borrowing Chat #${requestId}`}</h3>
            {chat && (
              <small className="muted-text">
                {chat.borrowerName} â†” {chat.ownerName} Â·{" "}
                {wsConnected ? "Live WebSocket" : "Standard Sync"}
              </small>
            )}
          </div>
          <button type="button" className="btn-outline" onClick={onClose}>
            Close
          </button>
        </div>

        {error && <p role="alert" className="alert-banner alert-error">{error}</p>}

        {loading ? (
          <p role="status">Loading chat...</p>
        ) : chat?.isDeleted ? (
          <div className="chat-status-banner blocked">
            This chat was deleted by an administrator following a review request.
          </div>
        ) : (
          <>
            {chat?.isBlocked && (
              <div className="chat-status-banner blocked">
                <strong>Chat Stopped by Administrator:</strong> {chat.blockReason}
              </div>
            )}

            {chat?.isAdminReviewRequested && !chat?.isBlocked && (
              <div className="chat-status-banner review">
                <strong>Admin Review Requested:</strong> {chat.adminReviewReason}
              </div>
            )}

            <div className="chat-messages">
              {!chat?.messages || chat.messages.length === 0 ? (
                <p className="muted-text">No messages yet. Start the conversation below.</p>
              ) : (
                chat.messages.map((m) => {
                  const isMine = m.senderUserId === user?.userId;
                  return (
                    <div key={m.chatMessageId} className={`chat-bubble ${isMine ? "mine" : "theirs"}`}>
                      <div className="chat-bubble-meta">
                        <strong>{m.senderName}</strong>
                        <span>{new Date(m.sentAt).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</span>
                      </div>
                      <p>{m.Content ?? m.content}</p>
                    </div>
                  );
                })
              )}
              <div ref={messagesEndRef} />
            </div>

            {!chat?.isBlocked && (
              <form className="chat-input-row" onSubmit={handleSend}>
                <input
                  type="text"
                  maxLength={2000}
                  placeholder="Write a message..."
                  aria-label="Chat message"
                  value={messageText}
                  onChange={(e) => setMessageText(e.target.value)}
                />
                <button type="submit" className="btn-primary" disabled={sending || !messageText.trim()}>
                  {sending ? "Sending..." : "Send"}
                </button>
              </form>
            )}

            {!chat?.isAdminReviewRequested && !chat?.isBlocked && (
              <div className="chat-moderation-footer">
                {!reportOpen ? (
                  <button
                    type="button"
                    className="action-btn action-danger"
                    onClick={() => setReportOpen(true)}
                  >
                    Request Admin Review
                  </button>
                ) : (
                  <form className="panel-form" onSubmit={handleReportSubmit}>
                    <label htmlFor="chat-report-reason">Why should an administrator review this chat?</label>
                    <textarea
                      id="chat-report-reason"
                      rows={2}
                      required
                      maxLength={500}
                      placeholder="Describe the issue..."
                      value={reportReason}
                      onChange={(e) => setReportReason(e.target.value)}
                    />
                    <div className="modal-actions">
                      <button type="button" className="btn-outline" onClick={() => setReportOpen(false)}>
                        Cancel
                      </button>
                      <button type="submit" className="btn-danger" disabled={reporting || !reportReason.trim()}>
                        {reporting ? "Submitting..." : "Submit Review Request"}
                      </button>
                    </div>
                  </form>
                )}
              </div>
            )}
          </>
        )}
      </div>
    </div>
  );
}
