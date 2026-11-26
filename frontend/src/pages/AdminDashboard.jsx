import { useCallback, useEffect, useState } from "react";
import AppNavbar from "../components/AppNavbar";
import { useAuth } from "../context/AuthContext";
import api, { extractApiError } from "../services/api";

export default function AdminDashboard() {
  const { user: currentUser } = useAuth();

  const [stats, setStats] = useState(null);
  const [usersData, setUsersData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 10, totalPages: 1 });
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
    </div>
  );
}
