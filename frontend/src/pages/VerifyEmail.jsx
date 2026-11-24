import { useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { extractApiError } from "../services/api";
import studentEquipment from "../assets/student-equipment.png";

export default function VerifyEmail() {
  const { verifyEmail, resendVerification } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();

  const [email, setEmail] = useState(() => location.state?.email || "");
  const [code, setCode] = useState("");
  const [error, setError] = useState("");
  const [infoMessage, setInfoMessage] = useState(() => location.state?.infoMessage || "");
  const [submitting, setSubmitting] = useState(false);
  const [resending, setResending] = useState(false);

  async function handleVerify(e) {
    e.preventDefault();
    setError("");
    setInfoMessage("");

    if (!email.trim() || !/^\d{6}$/.test(code.trim())) {
      setError("Please enter your email address and the 6-digit verification code.");
      return;
    }

    setSubmitting(true);
    try {
      const res = await verifyEmail(email.trim(), code.trim());
      navigate("/login", {
        replace: true,
        state: {
          email: email.trim(),
          infoMessage: res.message || "Email verified! You can now log in.",
        },
      });
    } catch (err) {
      const parsed = extractApiError(err, "Verification failed. Please check the code.");
      setError(parsed.message);
    } finally {
      setSubmitting(false);
    }
  }

  async function handleResend() {
    setError("");
    setInfoMessage("");

    if (!email.trim()) {
      setError("Please enter your email address first.");
      return;
    }

    setResending(true);
    try {
      const res = await resendVerification(email.trim());
      setInfoMessage(res.message);
    } catch (err) {
      const parsed = extractApiError(err, "Unable to resend verification code.");
      setError(parsed.message);
    } finally {
      setResending(false);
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

          <h2>Verify Your Email.</h2>
          <p>
            Check your inbox for the 6-digit verification code sent via email.
            Verifying your account keeps the Borrowly student community trusted and secure.
          </p>
          <img
            src={studentEquipment}
            alt="Laptop, Arduino kit, networking equipment, calculator and textbooks"
            className="student-equipment-illustration"
          />
        </div>
      </section>

      <section className="auth-form-section">
        <form className="auth-card" onSubmit={handleVerify}>
          <h2>Check your inbox</h2>
          <p>Enter the 6-digit verification code sent to your email address.</p>

          {infoMessage && (
            <p className="auth-success" role="status">
              {infoMessage}
            </p>
          )}

          <label htmlFor="verifyEmail">Email address</label>
          <input
            id="verifyEmail"
            type="email"
            placeholder="Enter your email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />

          <label htmlFor="verifyCode">6-digit code</label>
          <input
            id="verifyCode"
            type="text"
            inputMode="numeric"
            maxLength={6}
            placeholder="123456"
            className="otp-input"
            value={code}
            onChange={(e) => setCode(e.target.value.replace(/\D/g, "").slice(0, 6))}
          />

          {error && (
            <p className="error" role="alert">
              {error}
            </p>
          )}

          <button type="submit" className="login-button" disabled={submitting}>
            {submitting ? "Verifying..." : "Verify Email"}
          </button>

          <button
            type="button"
            className="secondary-auth-button"
            onClick={handleResend}
            disabled={resending}
          >
            {resending ? "Sending new code..." : "Resend Verification Code"}
          </button>

          <p className="register-text">
            Already verified? <Link to="/login">Back to Log In</Link>
          </p>
        </form>
      </section>
    </main>
  );
}
