import { useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import { useAuth } from "../context/AuthContext";
import api, { extractApiError } from "../services/api";

export default function Profile() {
  const { updateUserSnapshot, logout } = useAuth();
  const navigate = useNavigate();

  const [profile, setProfile] = useState(null);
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

  useEffect(() => {
    let active = true;

    async function loadProfile() {
      try {
        const res = await api.get("/profile");
        if (!active) return;

        setProfile(res.data);
        setProfileForm({
          fullName: res.data.fullName || "",
          phoneNumber: res.data.phoneNumber || "",
        });
      } catch (err) {
        if (!active) return;
        const parsed = extractApiError(err, "Failed to load profile.");
        setLoadError(parsed.message);
      } finally {
        if (active) setLoading(false);
      }
    }

    loadProfile();
    return () => {
      active = false;
    };
  }, []);

  async function handleSaveProfile(e) {
    e.preventDefault();
    setProfileSuccess("");
    setProfileError("");

    if (!profileForm.fullName.trim() || !profileForm.phoneNumber.trim()) {
      setProfileError("Full name and phone number are required.");
      return;
    }

    setProfileSaving(true);
    try {
      const res = await api.put("/profile", {
        fullName: profileForm.fullName.trim(),
        phoneNumber: profileForm.phoneNumber.trim(),
      });
      setProfile(res.data);
      updateUserSnapshot(res.data);
      setProfileForm({
        fullName: res.data.fullName,
        phoneNumber: res.data.phoneNumber,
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

    if (!currentPassword || !newPassword || !confirmNewPassword) {
      setPasswordError("Please fill in all password fields.");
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
          state: { infoMessage: "Your password was changed. Please log in with your new password." },
        });
      }, 1500);
    } catch (err) {
      const parsed = extractApiError(err, "Unable to change password.");
      setPasswordError(parsed.message);
    } finally {
      setPasswordSaving(false);
    }
  }

  return (
    <div className="app-shell">
      <AppNavbar />
      <main className="page-container">
        <div className="page-header">
          <div>
            <h1>My Profile</h1>
            <p className="page-subtitle">Manage your Borrowly account information and password security.</p>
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
              </div>

              <dl className="summary-meta">
                <div>
                  <dt>User ID</dt>
                  <dd>#{profile.userId}</dd>
                </div>
                <div>
                  <dt>Phone</dt>
                  <dd>{profile.phoneNumber}</dd>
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
                    <label htmlFor="profilePhone">Phone number</label>
                    <input
                      id="profilePhone"
                      type="tel"
                      maxLength={30}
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
                <h3>Change Password</h3>
                <p className="muted-text">
                  Updating your password revokes all active sessions for security.
                </p>

                <form className="panel-form" onSubmit={handleChangePassword}>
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
                    {passwordSaving ? "Updating Password..." : "Update Password"}
                  </button>
                </form>
              </section>
            </div>
          </div>
        )}
      </main>
    </div>
  );
}
