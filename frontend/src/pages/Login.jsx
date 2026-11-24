import Register from "./Register";
import { useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import GoogleSignInButton from "../components/GoogleSignInButton";
import { useAuth } from "../context/AuthContext";
import { extractApiError } from "../services/api";
import studentEquipment from "../assets/student-equipment.png";

export default function Login({ initialMode = "login" }) {
  const { login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const [email, setEmail] = useState(() => location.state?.email || "");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [errorCode, setErrorCode] = useState("");
  const [infoMessage, setInfoMessage] = useState(() => location.state?.infoMessage || "");
  const [submitting, setSubmitting] = useState(false);
  const [aboutOpen, setAboutOpen] = useState(false);

  const showRegister = initialMode === "register";

  async function handleSubmit(e) {
    e.preventDefault();
    setInfoMessage("");
    setErrorCode("");

    if (!email.trim() || !password) {
      setError("Please fill in all fields.");
      return;
    }

    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) {
      setError("Please enter a valid email address.");
      return;
    }

    setError("");
    setSubmitting(true);

    try {
      const response = await login(email.trim(), password);
      if (response.user?.role === "Admin") {
        navigate("/admin", { replace: true });
      } else {
        navigate("/profile", { replace: true });
      }
    } catch (err) {
      const parsed = extractApiError(err, "Unable to log in. Please try again.");
      setError(parsed.message);
      setErrorCode(parsed.code);
    } finally {
      setSubmitting(false);
    }
  }

  const brandContent = (
    <>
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

          <svg
            className="crayon-underline"
            viewBox="0 0 400 50"
            preserveAspectRatio="none"
            aria-hidden="true"
          >
            <defs>
              <linearGradient id="crayonFade" x1="0%" y1="0%" x2="100%" y2="0%">
                <stop offset="0%" stopColor="#E8A44C" stopOpacity="1" />
                <stop offset="55%" stopColor="#E8A44C" stopOpacity="0.9" />
                <stop offset="100%" stopColor="#E8A44C" stopOpacity="0" />
              </linearGradient>

              <filter id="crayonTexture" x="-10%" y="-60%" width="120%" height="220%">
                <feTurbulence
                  type="fractalNoise"
                  baseFrequency="0.12 0.8"
                  numOctaves="3"
                  seed="7"
                  result="noise"
                />
                <feDisplacementMap
                  in="SourceGraphic"
                  in2="noise"
                  scale="3"
                  xChannelSelector="R"
                  yChannelSelector="G"
                />
              </filter>
            </defs>

            <path
              d="M 12 38 Q 190 -12 390 38"
              fill="none"
              stroke="url(#crayonFade)"
              strokeWidth="9"
              strokeLinecap="round"
              filter="url(#crayonTexture)"
            />

            <path
              d="M 15 40 Q 190 -9 387 40"
              fill="none"
              stroke="url(#crayonFade)"
              strokeWidth="2"
              strokeOpacity="0.45"
              strokeDasharray="4 3 2 5"
            />
          </svg>
        </div>
      </div>

      <h2>Borrow Student Equipment.</h2>
      <p>
        A community platform for university students to borrow
        and lend academic equipment, course kits, and study resources.
        Save money, support each other, and make university life easier.
      </p>

      <div className="borrow-categories">
        <span>💻 Laptops</span>
        <span>🔌 Arduino Kits</span>
        <span>🌐 Networking</span>
        <span>🧮 Calculators</span>
      </div>
      <img
        src={studentEquipment}
        alt="Laptop, Arduino kit, networking equipment, calculator and textbooks"
        className="student-equipment-illustration"
      />
    </>
  );

  return (
    <main className="auth-layout">
      <section className="auth-brand">
        <div className="brand-content">{brandContent}</div>
      </section>

      <section className="auth-form-section">
        <header className="mobile-header">
          <strong>Borrowly.</strong>
          <button
            type="button"
            className="about-button"
            onClick={() => setAboutOpen(true)}
          >
            ⓘ About Borrowly
          </button>
        </header>

        {showRegister ? (
          <Register
            onLogin={() => {
              navigate("/login", { replace: true });
            }}
          />
        ) : (
          <form className="auth-card" onSubmit={handleSubmit}>
            <h2>Welcome back!</h2>
            <p>Log in to borrow and share equipment.</p>

            {infoMessage && (
              <p className="auth-success" role="status">
                {infoMessage}
              </p>
            )}

            <label htmlFor="email">Email address</label>
            <input
              id="email"
              type="email"
              placeholder="Enter your email"
              autoComplete="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />

            <label htmlFor="password">Password</label>
            <input
              id="password"
              type="password"
              placeholder="Enter your password"
              autoComplete="current-password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />

            <div className="forgot-password-row">
              <Link to="/forgot-password">Forgot password?</Link>
            </div>

            {error && (
              <div className="error" role="alert">
                <span>{error}</span>
                {errorCode === "EMAIL_NOT_VERIFIED" && (
                  <div style={{ marginTop: "6px" }}>
                    <a
                      href="#verify-email"
                      onClick={(e) => {
                        e.preventDefault();
                        navigate("/verify-email", { state: { email: email.trim() } });
                      }}
                    >
                      Verify your email address now
                    </a>
                  </div>
                )}
              </div>
            )}

            <button type="submit" className="login-button" disabled={submitting}>
              {submitting ? "Logging In..." : "Log In"}
            </button>

            <GoogleSignInButton text="continue_with" onError={setError} />

            <p className="register-text">
              New here?{" "}
              <a
                href="#register"
                onClick={(e) => {
                  e.preventDefault();
                  navigate("/register", { replace: true });
                }}
              >
                Create an account
              </a>
            </p>
          </form>
        )}
      </section>

      {aboutOpen && (
        <div
          className="drawer-overlay"
          onClick={() => setAboutOpen(false)}
        >
          <aside
            className="about-drawer"
            role="dialog"
            aria-modal="true"
            aria-label="About Borrowly"
            onClick={(e) => e.stopPropagation()}
          >
            <button
              type="button"
              className="close-drawer"
              onClick={() => setAboutOpen(false)}
              aria-label="Close About Borrowly"
            >
              ✕
            </button>
            <div className="brand-content">{brandContent}</div>
          </aside>
        </div>
      )}
    </main>
  );
}
