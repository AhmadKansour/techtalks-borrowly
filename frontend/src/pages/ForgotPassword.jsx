import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import PasswordStrengthMeter from "../components/PasswordStrengthMeter";
import { useAuth } from "../context/AuthContext";
import { extractApiError } from "../services/api";
import studentEquipment from "../assets/student-equipment.png";

export default function ForgotPassword() {
  const { forgotPassword, verifyResetCode, resetPassword } = useAuth();
  const navigate = useNavigate();

  const [step, setStep] = useState(1); // 1 = email, 2 = check code, 3 = new password + confirm
  const [email, setEmail] = useState("");
  const [code, setCode] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [infoMessage, setInfoMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function handleRequestCode(e) {
    e.preventDefault();
    setError("");
    setInfoMessage("");

    if (!email.trim() || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) {
      setError("Please enter a valid email address.");
      return;
    }

    setBusy(true);
    try {
      const res = await forgotPassword(email.trim());
      setInfoMessage(res.message);
      setStep(2);
    } catch (err) {
      const parsed = extractApiError(err, "Unable to send reset code.");
      setError(parsed.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleVerifyCode(e) {
    e.preventDefault();
    setError("");
    setInfoMessage("");

    if (!/^\d{6}$/.test(code.trim())) {
      setError("Please enter the 6-digit code sent to your email.");
      return;
    }

    setBusy(true);
    try {
      const res = await verifyResetCode(email.trim(), code.trim());
      setInfoMessage(res.message);
      setStep(3);
    } catch (err) {
      const parsed = extractApiError(err, "Invalid or expired reset code.");
      setError(parsed.message);
    } finally {
      setBusy(false);
    }
  }

  async function handleResetPassword(e) {
    e.preventDefault();
    setError("");
    setInfoMessage("");

    if (
      newPassword.length < 8 ||
      !/[A-Z]/.test(newPassword) ||
      !/[a-z]/.test(newPassword) ||
      !/\d/.test(newPassword)
    ) {
      setError("Password must be at least 8 characters and include uppercase, lowercase, and a digit.");
      return;
    }

    if (newPassword !== confirmPassword) {
      setError("Passwords do not match.");
      return;
    }

    setBusy(true);
    try {
      const res = await resetPassword({
        email: email.trim(),
        code: code.trim(),
        newPassword,
        confirmPassword,
      });

      navigate("/login", {
        replace: true,
        state: {
          email: email.trim(),
          infoMessage: res.message || "Password reset successfully! Please log in.",
        },
      });
    } catch (err) {
      const parsed = extractApiError(err, "Unable to reset password.");
      setError(parsed.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="auth-layout">
      <section className="auth-brand">
        <div className="brand-content">
          <div className="brand-logo">
            <span className="graduation-icon" aria-hidden="true">
              <svg viewBox="0 0 64 64" width="62" height="62" fill="none">
                <path d="M5 23 32 10l27 13-27 13L5 23Z" stroke="currentColor" strokeWidth="3.5" strokeLinejoin="round" />
                <path d="M16 29v15c10 9 22 9 32 0V29" stroke="currentColor" strokeWidth="3.5" strokeLinejoin="round" />
                <path d="M59 23v22" stroke="currentColor" strokeWidth="3.5" strokeLinecap="round" />
              </svg>
            </span>
            <div className="brand-title">
              <h1>Borrowly.</h1>
            </div>
          </div>

          <h2>Recover Your Account.</h2>
          <p>
            Reset your password securely in three steps: request a 6-digit email code,
            verify the code, and choose a strong new password.
          </p>
          <img
            src={studentEquipment}
            alt="Laptop, Arduino kit, networking equipment, calculator and textbooks"
            className="student-equipment-illustration"
          />
        </div>
      </section>

      <section className="auth-form-section">
        {step === 1 && (
          <form className="auth-card" onSubmit={handleRequestCode}>
            <h2>Forgot password?</h2>
            <p>Enter your account email and we will send you a 6-digit reset code.</p>

            <label htmlFor="forgotEmail">Email address</label>
            <input
              id="forgotEmail"
              type="email"
              placeholder="Enter your email"
              autoComplete="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />

            {error && <p className="error" role="alert">{error}</p>}

            <button type="submit" className="login-button" disabled={busy}>
              {busy ? "Sending Code..." : "Send Reset Code"}
            </button>

            <p className="register-text">
              Remembered your password? <Link to="/login">Back to Log In</Link>
            </p>
          </form>
        )}

        {step === 2 && (
          <form className="auth-card" onSubmit={handleVerifyCode}>
            <h2>Verify reset code</h2>
            <p>Enter the 6-digit reset code sent to {email}.</p>

            {infoMessage && <p className="auth-success" role="status">{infoMessage}</p>}

            <label htmlFor="resetCode">6-digit reset code</label>
            <input
              id="resetCode"
              type="text"
              inputMode="numeric"
              maxLength={6}
              placeholder="123456"
              className="otp-input"
              value={code}
              onChange={(e) => setCode(e.target.value.replace(/\D/g, "").slice(0, 6))}
            />

            {error && <p className="error" role="alert">{error}</p>}

            <button type="submit" className="login-button" disabled={busy}>
              {busy ? "Checking Code..." : "Verify Code"}
            </button>

            <button
              type="button"
              className="secondary-auth-button"
              disabled={busy}
              onClick={handleRequestCode}
            >
              Resend Reset Code
            </button>

            <p className="register-text">
              <a
                href="#back"
                onClick={(e) => {
                  e.preventDefault();
                  setStep(1);
                  setError("");
                }}
              >
                Use a different email
              </a>
            </p>
          </form>
        )}

        {step === 3 && (
          <form className="auth-card" onSubmit={handleResetPassword}>
            <h2>Set new password</h2>
            <p>Create a strong new password for {email}.</p>

            {infoMessage && <p className="auth-success" role="status">{infoMessage}</p>}

            <label htmlFor="resetNewPassword">New password</label>
            <input
              id="resetNewPassword"
              type="password"
              autoComplete="new-password"
              placeholder="Create a strong password"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
            />

            <PasswordStrengthMeter password={newPassword} />

            <label htmlFor="resetConfirmPassword">Confirm new password</label>
            <input
              id="resetConfirmPassword"
              type="password"
              autoComplete="new-password"
              placeholder="Confirm your new password"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
            />

            {error && <p className="error" role="alert">{error}</p>}

            <button type="submit" className="login-button" disabled={busy}>
              {busy ? "Resetting Password..." : "Confirm Password Reset"}
            </button>
          </form>
        )}
      </section>
    </main>
  );
}
