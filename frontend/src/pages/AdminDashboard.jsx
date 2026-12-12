import { useCallback, useEffect, useState } from "react";
import AppNavbar from "../components/AppNavbar";
import { useAuth } from "../context/AuthContext";
import api, { extractApiError } from "../services/api";
import {
  finalizeAdminDispute,
  getAdminDisputes,
  resolveAdminDispute,
} from "../services/borrowing";
import {
  blockAdminChat,
  deleteAdminChat,
  getAdminFlaggedChat,
  getAdminFlaggedChats,
} from "../services/chat";

export default function AdminDashboard() {
  const { user: currentUser } = useAuth();

  const [activeTab, setActiveTab] = useState("users");
  const [stats, setStats] = useState(null);
  const [usersData, setUsersData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 10, totalPages: 1 });
  const [disputes, setDisputes] = useState([]);
  const [disputesLoading, setDisputesLoading] = useState(false);
  const [disputeTarget, setDisputeTarget] = useState(null);
  const [resolutionNote, setResolutionNote] = useState("");
  const [finalizeOnResolve, setFinalizeOnResolve] = useState(true);
  const [flaggedChats, setFlaggedChats] = useState([]);
  const [chatsLoading, setChatsLoading] = useState(false);
  const [chatTranscript, setChatTranscript] = useState(null);
  const [blockChatTarget, setBlockChatTarget] = useState(null);
  const [blockChatReason, setBlockChatReason] = useState("");
  const [loading, setLoading] = useState(true);
  const [feedback, setFeedback] = useState({ type: "", text: "" });

  const [filters, setFilters] = useState({
    search: "",
    role: "",
    status: "",
    page: 1,
    pageSize: 10,
  });

  // Modals
  const [createOpen, setCreateOpen] = useState(false);
  const [createForm, setCreateForm] = useState({
    fullName: "",
    email: "",
    phoneNumber: "",
    password: "",
    role: "Student",
    markEmailVerified: true,
  });
  const [modalBusy, setModalBusy] = useState(false);
  const [modalError, setModalError] = useState("");

  const [suspendTarget, setSuspendTarget] = useState(null);
  const [suspendReason, setSuspendReason] = useState("");

  const [roleTarget, setRoleTarget] = useState(null);
  const [selectedRole, setSelectedRole] = useState("Student");

  const [deleteTarget, setDeleteTarget] = useState(null);
  const [detailUser, setDetailUser] = useState(null);

  const fetchDashboard = useCallback(async () => {
    const params = {
      page: filters.page,
      pageSize: filters.pageSize,
    };
    if (filters.search.trim()) params.search = filters.search.trim();
    if (filters.role) params.role = filters.role;
    if (filters.status) params.status = filters.status;

    const [statsRes, usersRes] = await Promise.all([
      api.get("/admin/dashboard"),
      api.get("/admin/users", { params }),
    ]);

    return { stats: statsRes.data, users: usersRes.data };
  }, [filters]);

  const loadDashboard = useCallback(async () => {
    setLoading(true);
    try {
      const data = await fetchDashboard();
      setStats(data.stats);
      setUsersData(data.users);
    } catch (err) {
      const parsed = extractApiError(err, "Failed to load admin dashboard.");
      setFeedback({ type: "error", text: parsed.message });
    } finally {
      setLoading(false);
    }
  }, [fetchDashboard]);

  useEffect(() => {
    let active = true;

    fetchDashboard()
      .then((data) => {
        if (!active) return;
        setStats(data.stats);
        setUsersData(data.users);
      })
      .catch((err) => {
        if (!active) return;
        const parsed = extractApiError(err, "Failed to load admin dashboard.");
        setFeedback({ type: "error", text: parsed.message });
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [fetchDashboard]);

  const loadDisputes = useCallback(async () => {
    setDisputesLoading(true);
    try {
      const data = await getAdminDisputes();
      setDisputes(Array.isArray(data) ? data : []);
    } catch (err) {
      const parsed = extractApiError(err, "Failed to load return disputes.");
      setFeedback({ type: "error", text: parsed.message });
    } finally {
      setDisputesLoading(false);
    }
  }, []);

  useEffect(() => {
    if (activeTab !== "disputes") return;
    let active = true;

    getAdminDisputes()
      .then((data) => {
        if (active) setDisputes(Array.isArray(data) ? data : []);
      })
      .catch((err) => {
        if (active) {
          const parsed = extractApiError(err, "Failed to load return disputes.");
          setFeedback({ type: "error", text: parsed.message });
        }
      })
      .finally(() => {
        if (active) setDisputesLoading(false);
      });

    return () => {
      active = false;
    };
  }, [activeTab]);

  const loadFlaggedChats = useCallback(async () => {
    setChatsLoading(true);
    try {
      const data = await getAdminFlaggedChats();
      setFlaggedChats(Array.isArray(data) ? data : []);
    } catch (err) {
      setFeedback({
        type: "error",
        text: extractApiError(err, "Failed to load flagged chats.").message,
      });
    } finally {
      setChatsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (activeTab !== "chats") return;
    let active = true;

    getAdminFlaggedChats()
      .then((data) => {
        if (active) setFlaggedChats(Array.isArray(data) ? data : []);
      })
      .catch((err) => {
        if (active) {
          setFeedback({
            type: "error",
            text: extractApiError(err, "Failed to load flagged chats.").message,
          });
        }
      })
      .finally(() => {
        if (active) setChatsLoading(false);
      });

    return () => {
      active = false;
    };
  }, [activeTab]);

  async function handleViewFlaggedChat(requestId) {
    try {
      const data = await getAdminFlaggedChat(requestId);
      setChatTranscript(data);
    } catch (err) {
      setFeedback({
        type: "error",
        text: extractApiError(err, "Unable to load chat transcript.").message,
      });
    }
  }

  async function handleBlockChat(e) {
    e.preventDefault();
    if (!blockChatTarget || !blockChatReason.trim()) return;
    setModalError("");
    setModalBusy(true);
    try {
      const updated = await blockAdminChat(blockChatTarget.requestId, blockChatReason.trim());
      setFlaggedChats((prev) =>
        prev.map((c) =>
          c.requestId === updated.requestId
            ? { ...c, isBlocked: updated.isBlocked, blockReason: updated.blockReason }
            : c
        )
      );
      if (chatTranscript?.requestId === updated.requestId) {
        setChatTranscript(updated);
      }
      setBlockChatTarget(null);
      setBlockChatReason("");
      setFeedback({ type: "success", text: "Chat stopped and participants notified." });
    } catch (err) {
      setModalError(extractApiError(err, "Unable to stop chat.").message);
    } finally {
      setModalBusy(false);
    }
  }

  async function handleDeleteChat(requestId) {
    try {
      await deleteAdminChat(requestId);
      setFlaggedChats((prev) => prev.filter((c) => c.requestId !== requestId));
      if (chatTranscript?.requestId === requestId) {
        setChatTranscript(null);
      }
      setFeedback({ type: "success", text: "Chat deleted." });
    } catch (err) {
      setFeedback({
        type: "error",
        text: extractApiError(err, "Unable to delete chat.").message,
      });
    }
  }

  async function handleResolveDispute(e) {
    e.preventDefault();
    if (!disputeTarget) return;
    setModalError("");
    setModalBusy(true);
    try {
      const updated = await resolveAdminDispute(
        disputeTarget.requestId,
        resolutionNote.trim(),
        finalizeOnResolve
      );
      setDisputes((prev) =>
        prev.map((d) => (d.requestId === updated.requestId ? updated : d))
      );
      setDisputeTarget(null);
      setResolutionNote("");
      setFinalizeOnResolve(true);
      setFeedback({
        type: "success",
        text: finalizeOnResolve
          ? "Dispute resolved and return finalized."
          : "Dispute resolved.",
      });
    } catch (err) {
      setModalError(extractApiError(err, "Unable to resolve dispute.").message);
    } finally {
      setModalBusy(false);
    }
  }

  async function handleFinalizeDispute(requestId) {
    try {
      const updated = await finalizeAdminDispute(requestId);
      setDisputes((prev) =>
        prev.map((d) => (d.requestId === updated.requestId ? updated : d))
      );
      setFeedback({ type: "success", text: "Return finalized and equipment marked available." });
    } catch (err) {
      setFeedback({
        type: "error",
        text: extractApiError(err, "Unable to finalize disputed return.").message,
      });
    }
  }

  async function handleCreateUser(e) {
    e.preventDefault();
    setModalError("");
    setModalBusy(true);

    try {
      await api.post("/admin/users", createForm);
      setCreateOpen(false);
      setCreateForm({
        fullName: "",
        email: "",
        phoneNumber: "",
        password: "",
        role: "Student",
        markEmailVerified: true,
      });
      setFeedback({ type: "success", text: "User created successfully." });
      await loadDashboard();
    } catch (err) {
      const parsed = extractApiError(err, "Unable to create user.");
      setModalError(parsed.message);
    } finally {
      setModalBusy(false);
    }
  }

  async function handleChangeRole(e) {
    e.preventDefault();
    if (!roleTarget) return;

    setModalError("");
    setModalBusy(true);

    try {
      await api.put(`/admin/users/${roleTarget.userId}/role`, { role: selectedRole });
      setRoleTarget(null);
      setFeedback({ type: "success", text: `Updated ${roleTarget.fullName}'s role to ${selectedRole}.` });
      await loadDashboard();
    } catch (err) {
      const parsed = extractApiError(err, "Unable to update user role.");
      setModalError(parsed.message);
    } finally {
      setModalBusy(false);
    }
  }

  async function handleSuspendUser(e) {
    e.preventDefault();
    if (!suspendTarget) return;

    setModalError("");
    setModalBusy(true);

    try {
      await api.post(`/admin/users/${suspendTarget.userId}/suspend`, { reason: suspendReason });
      setSuspendTarget(null);
      setSuspendReason("");
      setFeedback({ type: "success", text: `Blocked ${suspendTarget.fullName}.` });
      await loadDashboard();
    } catch (err) {
      const parsed = extractApiError(err, "Unable to suspend user.");
      setModalError(parsed.message);
    } finally {
      setModalBusy(false);
    }
  }

  async function handleReactivateUser(user) {
    setFeedback({ type: "", text: "" });
    try {
      await api.post(`/admin/users/${user.userId}/reactivate`);
      setFeedback({ type: "success", text: `Reactivated ${user.fullName}.` });
      await loadDashboard();
    } catch (err) {
      const parsed = extractApiError(err, "Unable to reactivate user.");
      setFeedback({ type: "error", text: parsed.message });
    }
  }

  async function handleDeleteUser() {
    if (!deleteTarget) return;

    setModalError("");
    setModalBusy(true);

    try {
      const res = await api.delete(`/admin/users/${deleteTarget.userId}`);
      setDeleteTarget(null);
      setFeedback({ type: "success", text: res.data.message || "User removed." });
      await loadDashboard();
    } catch (err) {
      const parsed = extractApiError(err, "Unable to remove user.");
      setModalError(parsed.message);
    } finally {
      setModalBusy(false);
    }
  }

  async function openUserDetails(userId) {
    try {
      const res = await api.get(`/admin/users/${userId}`);
      setDetailUser(res.data);
    } catch (err) {
      const parsed = extractApiError(err, "Unable to fetch user details.");
      setFeedback({ type: "error", text: parsed.message });
    }
  }

  function renderStatusBadge(u) {
    if (u.isSuspended) {
      return <span className="status-badge status-suspended">Blocked</span>;
    }
    if (u.lockoutEnd && new Date(u.lockoutEnd) > new Date()) {
      return <span className="status-badge status-locked">Locked</span>;
    }
    if (!u.isEmailVerified) {
      return <span className="status-badge status-unverified">Unverified</span>;
    }
    return <span className="status-badge status-active">Active</span>;
  }

  return (
    <div className="app-shell">
      <AppNavbar />
      <main className="page-container">
        <div className="page-header">
          <div>
            <h1>Admin Dashboard</h1>
            <p className="page-subtitle">Manage Borrowly users, roles, email verification, and account access.</p>
          </div>
          <button
            type="button"
            className="btn-primary"
            onClick={() => {
              setModalError("");
              setCreateOpen(true);
            }}
          >
            + Add User
          </button>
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

        {stats && (
          <section className="stats-grid" aria-label="User statistics">
            <div className="stat-card">
              <span className="stat-label">Total Users</span>
              <strong className="stat-value">{stats.totalUsers}</strong>
            </div>
            <div className="stat-card">
              <span className="stat-label">Active Verified</span>
              <strong className="stat-value">{stats.activeUsers}</strong>
            </div>
            <div className="stat-card">
              <span className="stat-label">Blocked</span>
              <strong className="stat-value">{stats.suspendedUsers}</strong>
            </div>
            <div className="stat-card">
              <span className="stat-label">Unverified</span>
              <strong className="stat-value">{stats.unverifiedUsers}</strong>
            </div>
            <div className="stat-card">
              <span className="stat-label">Students</span>
              <strong className="stat-value">{stats.studentCount}</strong>
            </div>
            <div className="stat-card">
              <span className="stat-label">Admins</span>
              <strong className="stat-value">{stats.adminCount}</strong>
            </div>
          </section>
        )}

        <div className="admin-tabs" role="tablist" aria-label="Admin sections">
          <button
            type="button"
            role="tab"
            aria-selected={activeTab === "users"}
            className={activeTab === "users" ? "btn-primary" : "btn-outline"}
            onClick={() => setActiveTab("users")}
          >
            User Management
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={activeTab === "disputes"}
            className={activeTab === "disputes" ? "btn-primary" : "btn-outline"}
            onClick={() => {
              if (activeTab === "disputes") return;
              setDisputesLoading(true);
              setActiveTab("disputes");
            }}
          >
            Return Disputes
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={activeTab === "chats"}
            className={activeTab === "chats" ? "btn-primary" : "btn-outline"}
            onClick={() => {
              if (activeTab === "chats") return;
              setChatsLoading(true);
              setActiveTab("chats");
            }}
          >
            Chat Moderation
          </button>
        </div>

        {activeTab === "users" && (
        <section className="panel-card">
          <div className="toolbar">
            <input
              type="search"
              className="toolbar-search"
              placeholder="Search name, email, or phone..."
              value={filters.search}
              onChange={(e) =>
                setFilters((prev) => ({ ...prev, search: e.target.value, page: 1 }))
              }
            />

            <select
              value={filters.role}
              onChange={(e) =>
                setFilters((prev) => ({ ...prev, role: e.target.value, page: 1 }))
              }
              aria-label="Filter by role"
            >
              <option value="">All Roles</option>
              <option value="Student">Student</option>
              <option value="Admin">Admin</option>
            </select>

            <select
              value={filters.status}
              onChange={(e) =>
                setFilters((prev) => ({ ...prev, status: e.target.value, page: 1 }))
              }
              aria-label="Filter by status"
            >
              <option value="">All Statuses</option>
              <option value="active">Active</option>
              <option value="suspended">Blocked</option>
              <option value="unverified">Unverified</option>
              <option value="locked">Locked Out</option>
            </select>

            <button type="button" className="btn-outline" onClick={loadDashboard}>
              Refresh
            </button>
          </div>

          <div className="table-wrapper">
            <table className="users-table">
              <thead>
                <tr>
                  <th>User</th>
                  <th>Phone</th>
                  <th>Role</th>
                  <th>Status</th>
                  <th>Created</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {loading && (
                  <tr>
                    <td colSpan={6} className="empty-cell">Loading users...</td>
                  </tr>
                )}
                {!loading && usersData.items.length === 0 && (
                  <tr>
                    <td colSpan={6} className="empty-cell">No matching users found.</td>
                  </tr>
                )}
                {!loading &&
                  usersData.items.map((u) => {
                    const isSelf = currentUser?.userId === u.userId;
                    const isAdminTarget = u.role === "Admin";

                    return (
                      <tr key={u.userId}>
                        <td>
                          <div className="user-cell-name">
                            {u.fullName} {isSelf && <span className="self-tag">(You)</span>}
                          </div>
                          <div className="user-cell-email">{u.email}</div>
                        </td>
                        <td>{u.phoneNumber || "—"}</td>
                        <td>
                          <span className={`role-badge ${isAdminTarget ? "role-admin" : "role-student"}`}>
                            {u.role}
                          </span>
                        </td>
                        <td>{renderStatusBadge(u)}</td>
                        <td>{new Date(u.createdAt).toLocaleDateString()}</td>
                        <td>
                          <div className="row-actions">
                            <button
                              type="button"
                              className="action-btn"
                              onClick={() => openUserDetails(u.userId)}
                            >
                              Details
                            </button>

                            <button
                              type="button"
                              className="action-btn"
                              disabled={isSelf}
                              title={isSelf ? "Cannot change your own role" : "Change user role"}
                              onClick={() => {
                                setModalError("");
                                setRoleTarget(u);
                                setSelectedRole(u.role);
                              }}
                            >
                              Set Role
                            </button>

                            {u.isSuspended ? (
                              <button
                                type="button"
                                className="action-btn action-success"
                                onClick={() => handleReactivateUser(u)}
                              >
                                Unblock
                              </button>
                            ) : (
                              <button
                                type="button"
                                className="action-btn action-warn"
                                disabled={isSelf || isAdminTarget}
                                title={
                                  isSelf
                                    ? "Cannot block your own account"
                                    : isAdminTarget
                                    ? "Demote admin before blocking"
                                    : "Block user"
                                }
                                onClick={() => {
                                  setModalError("");
                                  setSuspendReason("");
                                  setSuspendTarget(u);
                                }}
                              >
                                Block
                              </button>
                            )}

                            <button
                              type="button"
                              className="action-btn action-danger"
                              disabled={isSelf || isAdminTarget}
                              title={
                                isSelf
                                  ? "Cannot remove your own account"
                                  : isAdminTarget
                                  ? "Demote admin before removing"
                                  : "Remove user"
                              }
                              onClick={() => {
                                setModalError("");
                                setDeleteTarget(u);
                              }}
                            >
                              Remove
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  })}
              </tbody>
            </table>
          </div>

          <div className="pagination-bar">
            <span className="muted-text">
              Showing page {usersData.page} of {Math.max(1, usersData.totalPages)} ({usersData.totalCount} total users)
            </span>
            <div className="pagination-buttons">
              <button
                type="button"
                className="btn-outline"
                disabled={filters.page <= 1}
                onClick={() => setFilters((p) => ({ ...p, page: p.page - 1 }))}
              >
                Previous
              </button>
              <button
                type="button"
                className="btn-outline"
                disabled={filters.page >= usersData.totalPages}
                onClick={() => setFilters((p) => ({ ...p, page: p.page + 1 }))}
              >
                Next
              </button>
            </div>
          </div>
        </section>
        )}

        {activeTab === "disputes" && (
          <section className="panel-card" aria-label="Return disputes">
            <div className="toolbar">
              <h2>Return Disputes</h2>
              <button type="button" className="btn-outline" onClick={loadDisputes} disabled={disputesLoading}>
                {disputesLoading ? "Refreshing..." : "Refresh"}
              </button>
            </div>

            {disputesLoading ? (
              <p role="status">Loading return disputes...</p>
            ) : disputes.length === 0 ? (
              <p className="muted-text">No return disputes have been reported.</p>
            ) : (
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Request</th>
                      <th>Equipment</th>
                      <th>Borrower / Owner</th>
                      <th>Dispute Status</th>
                      <th>Reason &amp; Resolution</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {disputes.map((d) => (
                      <tr key={d.requestId}>
                        <td>#{d.requestId}</td>
                        <td>{d.equipmentTitle}</td>
                        <td>
                          <div>{d.borrowerName}</div>
                          <small className="muted-text">Owner: {d.ownerName}</small>
                        </td>
                        <td>
                          <span
                            className={`status-badge ${
                              d.disputeStatus === "Open" ? "status-suspended" : "status-active"
                            }`}
                          >
                            {d.disputeStatus}
                          </span>
                        </td>
                        <td>
                          <div>{d.disputeReason}</div>
                          {d.resolutionNote && (
                            <small className="muted-text">Resolution: {d.resolutionNote}</small>
                          )}
                        </td>
                        <td>
                          <div className="table-actions">
                            {d.disputeStatus === "Open" && (
                              <button
                                type="button"
                                className="action-btn"
                                onClick={() => {
                                  setModalError("");
                                  setResolutionNote("");
                                  setFinalizeOnResolve(true);
                                  setDisputeTarget(d);
                                }}
                              >
                                Resolve
                              </button>
                            )}
                            {d.disputeStatus === "Resolved" && !d.returnCompletedAt && (
                              <button
                                type="button"
                                className="action-btn"
                                onClick={() => handleFinalizeDispute(d.requestId)}
                              >
                                Finalize Return
                              </button>
                            )}
                            {d.returnCompletedAt && (
                              <span className="muted-text">Finalized</span>
                            )}
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        )}

        {activeTab === "chats" && (
          <section className="panel-card" aria-label="Chat moderation">
            <div className="toolbar">
              <div>
                <h2>Flagged Chats</h2>
                <small className="muted-text">
                  Only chats where a participant requested administrator review are visible here.
                </small>
              </div>
              <button type="button" className="btn-outline" onClick={loadFlaggedChats} disabled={chatsLoading}>
                {chatsLoading ? "Refreshing..." : "Refresh"}
              </button>
            </div>

            {chatsLoading ? (
              <p role="status">Loading flagged chats...</p>
            ) : flaggedChats.length === 0 ? (
              <p className="muted-text">No chats have been flagged for review.</p>
            ) : (
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Request</th>
                      <th>Equipment</th>
                      <th>Participants</th>
                      <th>Review Reason</th>
                      <th>Status</th>
                      <th>Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {flaggedChats.map((c) => (
                      <tr key={c.requestId}>
                        <td>#{c.requestId}</td>
                        <td>{c.equipmentTitle}</td>
                        <td>
                          <div>{c.borrowerName}</div>
                          <small className="muted-text">Owner: {c.ownerName}</small>
                        </td>
                        <td>{c.adminReviewReason}</td>
                        <td>
                          <span className={`status-badge ${c.isBlocked ? "status-suspended" : "status-active"}`}>
                            {c.isBlocked ? "Stopped" : "Active"}
                          </span>
                        </td>
                        <td>
                          <div className="table-actions">
                            <button
                              type="button"
                              className="action-btn"
                              onClick={() => handleViewFlaggedChat(c.requestId)}
                            >
                              View Chat
                            </button>
                            {!c.isBlocked && (
                              <button
                                type="button"
                                className="action-btn action-danger"
                                onClick={() => {
                                  setModalError("");
                                  setBlockChatReason("");
                                  setBlockChatTarget(c);
                                }}
                              >
                                Stop Chat
                              </button>
                            )}
                            <button
                              type="button"
                              className="action-btn action-danger"
                              onClick={() => handleDeleteChat(c.requestId)}
                            >
                              Delete Chat
                            </button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        )}
      </main>

      {createOpen && (
        <div className="modal-overlay" onClick={() => setCreateOpen(false)}>
          <div className="modal-card" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
            <h3>Create New User</h3>
            <form className="panel-form" onSubmit={handleCreateUser}>
              <div className="form-field">
                <label htmlFor="createName">Full name</label>
                <input
                  id="createName"
                  required
                  value={createForm.fullName}
                  onChange={(e) => setCreateForm((p) => ({ ...p, fullName: e.target.value }))}
                />
              </div>

              <div className="form-field">
                <label htmlFor="createEmail">Email address</label>
                <input
                  id="createEmail"
                  type="email"
                  required
                  value={createForm.email}
                  onChange={(e) => setCreateForm((p) => ({ ...p, email: e.target.value }))}
                />
              </div>

              <div className="form-field">
                <label htmlFor="createPhone">Phone number</label>
                <input
                  id="createPhone"
                  type="tel"
                  required
                  placeholder="96170123456"
                  value={createForm.phoneNumber}
                  onChange={(e) => setCreateForm((p) => ({ ...p, phoneNumber: e.target.value }))}
                />
              </div>

              <div className="form-field">
                <label htmlFor="createPassword">Initial password</label>
                <input
                  id="createPassword"
                  type="password"
                  required
                  placeholder="Min 8 chars (upper, lower, digit)"
                  value={createForm.password}
                  onChange={(e) => setCreateForm((p) => ({ ...p, password: e.target.value }))}
                />
              </div>

              <div className="form-field">
                <label htmlFor="createRole">Role</label>
                <select
                  id="createRole"
                  value={createForm.role}
                  onChange={(e) => setCreateForm((p) => ({ ...p, role: e.target.value }))}
                >
                  <option value="Student">Student</option>
                  <option value="Admin">Admin</option>
                </select>
              </div>

              <label className="checkbox-row">
                <input
                  type="checkbox"
                  checked={createForm.markEmailVerified}
                  onChange={(e) =>
                    setCreateForm((p) => ({ ...p, markEmailVerified: e.target.checked }))
                  }
                />
                <span>Mark email as verified immediately</span>
              </label>

              {modalError && <p className="alert-banner alert-error">{modalError}</p>}

              <div className="modal-actions">
                <button type="button" className="btn-outline" onClick={() => setCreateOpen(false)}>
                  Cancel
                </button>
                <button type="submit" className="btn-primary" disabled={modalBusy}>
                  {modalBusy ? "Creating..." : "Create User"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {roleTarget && (
        <div className="modal-overlay" onClick={() => setRoleTarget(null)}>
          <div className="modal-card" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
            <h3>Update Role — {roleTarget.fullName}</h3>
            <form className="panel-form" onSubmit={handleChangeRole}>
              <div className="form-field">
                <label htmlFor="editRoleSelect">Select new role</label>
                <select
                  id="editRoleSelect"
                  value={selectedRole}
                  onChange={(e) => setSelectedRole(e.target.value)}
                >
                  <option value="Student">Student</option>
                  <option value="Admin">Admin</option>
                </select>
              </div>

              {modalError && <p className="alert-banner alert-error">{modalError}</p>}

              <div className="modal-actions">
                <button type="button" className="btn-outline" onClick={() => setRoleTarget(null)}>
                  Cancel
                </button>
                <button type="submit" className="btn-primary" disabled={modalBusy}>
                  {modalBusy ? "Saving..." : "Update Role"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {suspendTarget && (
        <div className="modal-overlay" onClick={() => setSuspendTarget(null)}>
          <div className="modal-card" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
            <h3>Block User — {suspendTarget.fullName}</h3>
            <p className="muted-text">
              Blocking immediately revokes active sessions and prevents login.
            </p>
            <form className="panel-form" onSubmit={handleSuspendUser}>
              <div className="form-field">
                <label htmlFor="suspendReason">Reason for blocking</label>
                <textarea
                  id="suspendReason"
                  rows={3}
                  maxLength={300}
                  required
                  placeholder="Enter reason (max 300 characters)..."
                  value={suspendReason}
                  onChange={(e) => setSuspendReason(e.target.value)}
                />
              </div>

              {modalError && <p className="alert-banner alert-error">{modalError}</p>}

              <div className="modal-actions">
                <button type="button" className="btn-outline" onClick={() => setSuspendTarget(null)}>
                  Cancel
                </button>
                <button type="submit" className="btn-danger" disabled={modalBusy}>
                  {modalBusy ? "Blocking..." : "Block Account"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {deleteTarget && (
        <div className="modal-overlay" onClick={() => setDeleteTarget(null)}>
          <div className="modal-card" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
            <h3>Remove User — {deleteTarget.fullName}</h3>
            <p className="muted-text">
              This soft-deletes the user account and revokes all active tokens while preserving historical borrowing records.
            </p>
            {modalError && <p className="alert-banner alert-error">{modalError}</p>}
            <div className="modal-actions">
              <button type="button" className="btn-outline" onClick={() => setDeleteTarget(null)}>
                Cancel
              </button>
              <button type="button" className="btn-danger" onClick={handleDeleteUser} disabled={modalBusy}>
                {modalBusy ? "Removing..." : "Confirm Remove"}
              </button>
            </div>
          </div>
        </div>
      )}

      {detailUser && (
        <div className="modal-overlay" onClick={() => setDetailUser(null)}>
          <div className="modal-card" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
            <h3>User Details — #{detailUser.userId}</h3>
            <dl className="summary-meta">
              <div><dt>Full Name</dt><dd>{detailUser.fullName}</dd></div>
              <div><dt>Email</dt><dd>{detailUser.email}</dd></div>
              <div><dt>Phone</dt><dd>{detailUser.phoneNumber || "Not provided"}</dd></div>
              <div><dt>Auth Provider</dt><dd>{detailUser.authProvider}</dd></div>
              <div><dt>Role</dt><dd>{detailUser.role}</dd></div>
              <div><dt>Verified</dt><dd>{detailUser.isEmailVerified ? `Yes (${new Date(detailUser.emailVerifiedAt).toLocaleString()})` : "No"}</dd></div>
              <div><dt>Failed Logins</dt><dd>{detailUser.failedLoginAttempts}</dd></div>
              <div><dt>Lockout End</dt><dd>{detailUser.lockoutEnd ? new Date(detailUser.lockoutEnd).toLocaleString() : "None"}</dd></div>
              <div><dt>Suspended</dt><dd>{detailUser.isSuspended ? `Yes — ${detailUser.suspensionReason}` : "No"}</dd></div>
            </dl>
            <div className="modal-actions">
              <button type="button" className="btn-primary" onClick={() => setDetailUser(null)}>
                Close
              </button>
            </div>
          </div>
        </div>
      )}

      {disputeTarget && (
        <div className="modal-overlay" onClick={() => setDisputeTarget(null)}>
          <div className="modal-card" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
            <h3>Resolve Dispute — Request #{disputeTarget.requestId}</h3>
            <p className="muted-text">
              <strong>Equipment:</strong> {disputeTarget.equipmentTitle}
            </p>
            <p className="muted-text">
              <strong>Reported issue:</strong> {disputeTarget.disputeReason}
            </p>
            <form className="panel-form" onSubmit={handleResolveDispute}>
              <div className="form-field">
                <label htmlFor="resolutionNoteInput">Resolution note</label>
                <textarea
                  id="resolutionNoteInput"
                  rows={3}
                  required
                  maxLength={1000}
                  placeholder="Document the administrative decision..."
                  value={resolutionNote}
                  onChange={(e) => setResolutionNote(e.target.value)}
                />
              </div>
              <label className="checkbox-inline">
                <input
                  type="checkbox"
                  checked={finalizeOnResolve}
                  onChange={(e) => setFinalizeOnResolve(e.target.checked)}
                />
                Finalize return and mark equipment available immediately
              </label>
              {modalError && <p className="alert-banner alert-error">{modalError}</p>}
              <div className="modal-actions">
                <button type="button" className="btn-outline" onClick={() => setDisputeTarget(null)}>
                  Cancel
                </button>
                <button type="submit" className="btn-primary" disabled={modalBusy || !resolutionNote.trim()}>
                  {modalBusy ? "Saving..." : "Submit Resolution"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {chatTranscript && (
        <div className="modal-overlay" onClick={() => setChatTranscript(null)}>
          <div className="modal-card chat-modal" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
            <div className="chat-modal-header">
              <div>
                <h3>Chat Transcript — {chatTranscript.equipmentTitle}</h3>
                <small className="muted-text">
                  {chatTranscript.borrowerName} ↔ {chatTranscript.ownerName}
                </small>
              </div>
              <button type="button" className="btn-outline" onClick={() => setChatTranscript(null)}>
                Close
              </button>
            </div>
            <div className="chat-status-banner review">
              <strong>Review Reason:</strong> {chatTranscript.adminReviewReason}
            </div>
            {chatTranscript.isBlocked && (
              <div className="chat-status-banner blocked">
                <strong>Stopped:</strong> {chatTranscript.blockReason}
              </div>
            )}
            <div className="chat-messages">
              {chatTranscript.messages?.length === 0 ? (
                <p className="muted-text">No messages in this chat.</p>
              ) : (
                chatTranscript.messages?.map((m) => (
                  <div key={m.chatMessageId} className="chat-bubble theirs">
                    <div className="chat-bubble-meta">
                      <strong>{m.senderName}</strong>
                      <span>{new Date(m.sentAt).toLocaleString()}</span>
                    </div>
                    <p>{m.content}</p>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      )}

      {blockChatTarget && (
        <div className="modal-overlay" onClick={() => setBlockChatTarget(null)}>
          <div className="modal-card" role="dialog" aria-modal="true" onClick={(e) => e.stopPropagation()}>
            <h3>Stop Chat — Request #{blockChatTarget.requestId}</h3>
            <p className="muted-text">
              Participants will no longer be able to send messages in this borrowing chat.
            </p>
            <form className="panel-form" onSubmit={handleBlockChat}>
              <div className="form-field">
                <label htmlFor="blockChatReasonInput">Reason for stopping chat</label>
                <textarea
                  id="blockChatReasonInput"
                  rows={3}
                  required
                  maxLength={500}
                  value={blockChatReason}
                  onChange={(e) => setBlockChatReason(e.target.value)}
                />
              </div>
              {modalError && <p className="alert-banner alert-error">{modalError}</p>}
              <div className="modal-actions">
                <button type="button" className="btn-outline" onClick={() => setBlockChatTarget(null)}>
                  Cancel
                </button>
                <button type="submit" className="btn-danger" disabled={modalBusy || !blockChatReason.trim()}>
                  {modalBusy ? "Stopping..." : "Confirm Stop Chat"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
