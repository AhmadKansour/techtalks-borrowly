import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import PasswordStrengthMeter from "../components/PasswordStrengthMeter";
import { useAuth } from "../context/AuthContext";
import api, { extractApiError, getStoredSession } from "../services/api";

export default function Profile() {
  const { updateUserSnapshot, logout, logoutAll } = useAuth();
  const navigate = useNavigate();

  const [profile, setProfile] = useState(null);
  const [sessions, setSessions] = useState([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState("");

  const [profileForm, setProfileForm] = useState({
    fullName: "",
    phoneNumber: "",
  });
  const [profileSaving, setProfileSaving] = useState(false);
  const [profileSuccess, setProfileSuccess] = useState("");
  const [profileError, setProfileError] = useState("");

  const [passwordForm, setPasswordForm] = useState({
    currentPassword: "",
    newPassword: "",
    confirmNewPassword: "",
  });
  const [passwordSaving, setPasswordSaving] = useState(false);
  const [passwordSuccess, setPasswordSuccess] = useState("");
  const [passwordError, setPasswordError] = useState("");

  const [sessionMessage, setSessionMessage] = useState("");

  useEffect(() => {
    let active = true;

    async function loadData() {
      try {
        const stored = getStoredSession();
        const [profileRes, sessionsRes] = await Promise.all([
          api.get("/profile"),
          api.get("/profile/sessions", {
            headers: stored?.refreshToken ? { "X-Refresh-Token": stored.refreshToken } : {},
          }),
        ]);

        if (!active) return;

        setProfile(profileRes.data);
        setSessions(sessionsRes.data || []);
        setProfileForm({
          fullName: profileRes.data.fullName || "",
          phoneNumber: profileRes.data.phoneNumber || "",
        });
      } catch (err) {
        if (!active) return;
        const parsed = extractApiError(err, "Failed to load profile.");
        setLoadError(parsed.message);
      } finally {
        if (active) setLoading(false);
      }
    }

    loadData();
    return () => {
      active = false;
    };
  }, []);

  async function handleSaveProfile(e) {
    e.preventDefault();
    setProfileSuccess("");
    setProfileError("");

    if (!profileForm.fullName.trim()) {
      setProfileError("Full name is required.");
      return;
    }

    if (profile?.authProvider === "Local" && !profileForm.phoneNumber.trim()) {
      setProfileError("Phone number is required.");
      return;
    }

    setProfileSaving(true);
    try {
      const res = await api.put("/profile", {
        fullName: profileForm.fullName.trim(),
        phoneNumber: profileForm.phoneNumber.trim() || null,
      });
      setProfile(res.data);
      updateUserSnapshot(res.data);
      setProfileForm({
        fullName: res.data.fullName,
        phoneNumber: res.data.phoneNumber || "",
      });
      setProfileSuccess("Profile updated successfully.");
    } catch (err) {
      const parsed = extractApiError(err, "Unable to update profile.");
      setProfileError(parsed.message);
    } finally {
      setProfileSaving(false);
    }
  }

  async function handleChangePassword(e) {
    e.preventDefault();
    setPasswordSuccess("");
    setPasswordError("");

    const { currentPassword, newPassword, confirmNewPassword } = passwordForm;

    if ((profile?.hasPassword && !currentPassword) || !newPassword || !confirmNewPassword) {
      setPasswordError("Please fill in all required password fields.");
      return;
    }

    if (newPassword.length < 8 || !/[A-Z]/.test(newPassword) || !/[a-z]/.test(newPassword) || !/\d/.test(newPassword)) {
      setPasswordError("New password must be at least 8 characters and include uppercase, lowercase, and a digit.");
      return;
    }

    if (newPassword !== confirmNewPassword) {
      setPasswordError("New passwords do not match.");
      return;
    }

    setPasswordSaving(true);
    try {
      const res = await api.put("/profile/password", {
        currentPassword,
        newPassword,
        confirmNewPassword,
      });
      setPasswordForm({
        currentPassword: "",
        newPassword: "",
        confirmNewPassword: "",
      });
      setPasswordSuccess(res.data.message || "Password updated. Redirecting to login...");

      setTimeout(async () => {
        await logout();
        navigate("/login", {
          replace: true,
          state: { infoMessage: "Your password was updated. Please log in with your new password." },
        });
      }, 1500);
    } catch (err) {
      const parsed = extractApiError(err, "Unable to change password.");
      setPasswordError(parsed.message);
    } finally {
      setPasswordSaving(false);
    }
  }

  async function handleRevokeSession(sessionId) {
    setSessionMessage("");
    try {
      await api.delete(`/profile/sessions/${sessionId}`);
      setSessions((prev) => prev.filter((s) => s.refreshTokenId !== sessionId));
      setSessionMessage("Session revoked successfully.");
    } catch (err) {
      const parsed = extractApiError(err, "Unable to revoke session.");
      setSessionMessage(parsed.message);
    }
  }

  async function handleLogoutAllDevices() {
    await logoutAll();
    navigate("/login", {
      replace: true,
      state: { infoMessage: "Signed out from all active devices." },
    });
  }

  return (
    <div className="app-shell">
      <AppNavbar />
      <main className="page-container">
        <div className="page-header">
          <div>
            <h1>My Profile</h1>
            <p className="page-subtitle">Manage your Borrowly account information, password, and active sessions.</p>
          </div>
        </div>

        {loading && <div className="panel-card">Loading profile...</div>}
        {loadError && <div className="alert-banner alert-error">{loadError}</div>}

        {!loading && profile && (
          <div className="profile-grid">
            <section className="panel-card profile-summary-card">
              <div className="profile-avatar">
                {profile.fullName.charAt(0).toUpperCase()}
              </div>
              <h2>{profile.fullName}</h2>
              <p className="muted-text">{profile.email}</p>

              <div className="badge-row">
                <span className={`role-badge ${profile.role === "Admin" ? "role-admin" : "role-student"}`}>
                  {profile.role}
                </span>
                <span className={`status-badge ${profile.isEmailVerified ? "status-active" : "status-unverified"}`}>
                  {profile.isEmailVerified ? "Email Verified" : "Unverified"}
                </span>
                <span className="status-badge status-provider">
                  {profile.authProvider} Sign-In
                </span>
              </div>

              <dl className="summary-meta">
                <div>
                  <dt>User ID</dt>
                  <dd>#{profile.userId}</dd>
                </div>
                <div>
                  <dt>Phone</dt>
                  <dd>{profile.phoneNumber || "Not set yet"}</dd>
                </div>
                <div>
                  <dt>Member Since</dt>
                  <dd>{new Date(profile.createdAt).toLocaleDateString()}</dd>
                </div>
                <div>
                  <dt>Last Updated</dt>
                  <dd>{profile.updatedAt ? new Date(profile.updatedAt).toLocaleString() : "—"}</dd>
                </div>
              </dl>
            </section>

            <div className="profile-forms-column">
              <section className="panel-card">
                <h3>Account Details</h3>
                <p className="muted-text">Update your display name and contact phone number.</p>

                <form className="panel-form" onSubmit={handleSaveProfile}>
                  <div className="form-field">
                    <label htmlFor="profileEmail">Email address (read-only)</label>
                    <input id="profileEmail" type="email" value={profile.email} disabled />
                  </div>

                  <div className="form-field">
                    <label htmlFor="profileFullName">Full name</label>
                    <input
                      id="profileFullName"
                      type="text"
                      maxLength={100}
                      value={profileForm.fullName}
                      onChange={(e) => setProfileForm((p) => ({ ...p, fullName: e.target.value }))}
                    />
                  </div>

                  <div className="form-field">
                    <label htmlFor="profilePhone">
                      Phone number {profile.authProvider !== "Local" ? "(optional for Google accounts)" : ""}
                    </label>
                    <input
                      id="profilePhone"
                      type="tel"
                      maxLength={30}
                      placeholder="96170123456"
                      value={profileForm.phoneNumber}
                      onChange={(e) => setProfileForm((p) => ({ ...p, phoneNumber: e.target.value }))}
                    />
                  </div>

                  {profileError && <p className="alert-banner alert-error">{profileError}</p>}
                  {profileSuccess && <p className="alert-banner alert-success">{profileSuccess}</p>}

                  <button type="submit" className="btn-primary" disabled={profileSaving}>
                    {profileSaving ? "Saving Changes..." : "Save Profile Changes"}
                  </button>
                </form>
              </section>

              <section className="panel-card">
                <h3>{profile.hasPassword ? "Change Password" : "Set Local Password"}</h3>
                <p className="muted-text">
                  {profile.hasPassword
                    ? "Updating your password revokes all active sessions for security."
                    : "Your account currently uses Google Sign-In. Set a password if you also want email/password login."}
                </p>

                <form className="panel-form" onSubmit={handleChangePassword}>
                  {profile.hasPassword && (
                    <div className="form-field">
                      <label htmlFor="currentPassword">Current password</label>
                      <input
                        id="currentPassword"
                        type="password"
                        autoComplete="current-password"
                        value={passwordForm.currentPassword}
                        onChange={(e) => setPasswordForm((p) => ({ ...p, currentPassword: e.target.value }))}
                      />
                    </div>
                  )}

                  <div className="form-field">
                    <label htmlFor="newPassword">New password</label>
                    <input
                      id="newPassword"
                      type="password"
                      autoComplete="new-password"
                      placeholder="Min 8 chars (upper, lower, digit)"
                      value={passwordForm.newPassword}
                      onChange={(e) => setPasswordForm((p) => ({ ...p, newPassword: e.target.value }))}
                    />
                    <PasswordStrengthMeter password={passwordForm.newPassword} />
                  </div>

                  <div className="form-field">
                    <label htmlFor="confirmNewPassword">Confirm new password</label>
                    <input
                      id="confirmNewPassword"
                      type="password"
                      autoComplete="new-password"
                      value={passwordForm.confirmNewPassword}
                      onChange={(e) => setPasswordForm((p) => ({ ...p, confirmNewPassword: e.target.value }))}
                    />
                  </div>

                  {passwordError && <p className="alert-banner alert-error">{passwordError}</p>}
                  {passwordSuccess && <p className="alert-banner alert-success">{passwordSuccess}</p>}

                  <button type="submit" className="btn-secondary" disabled={passwordSaving}>
                    {passwordSaving ? "Updating Password..." : profile.hasPassword ? "Update Password" : "Set Password"}
                  </button>
                </form>
              </section>

              <section className="panel-card">
                <div className="sessions-header">
                  <div>
                    <h3>Active Sessions</h3>
                    <p className="muted-text">Inspect signed-in devices and revoke tokens anytime.</p>
                  </div>
                  <button type="button" className="btn-danger" onClick={handleLogoutAllDevices}>
                    Sign Out All Devices
                  </button>
                </div>

                {sessionMessage && <p className="alert-banner alert-success" style={{ marginTop: "12px" }}>{sessionMessage}</p>}

                <div className="sessions-list">
                  {sessions.length === 0 && (
                    <p className="muted-text">No active refresh sessions recorded.</p>
                  )}
                  {sessions.map((s) => (
                    <div key={s.refreshTokenId} className="session-item">
                      <div>
                        <div className="session-title">
                          {s.userAgent ? s.userAgent.slice(0, 80) : "Unknown browser / client"}{" "}
                          {s.isCurrent && <span className="status-badge status-active">Current</span>}
                        </div>
                        <div className="session-meta">
                          IP: {s.createdByIp || "Unknown"} · Started {new Date(s.createdAt).toLocaleString()} · Expires {new Date(s.expiresAt).toLocaleDateString()}
                        </div>
                      </div>
                      <button
                        type="button"
                        className="action-btn action-danger"
                        onClick={() => handleRevokeSession(s.refreshTokenId)}
                      >
                        Revoke
                      </button>
                    </div>
                  ))}
                </div>
              </section>
            </div>
          </div>
        )}
      </main>
    </div>
  );
}
