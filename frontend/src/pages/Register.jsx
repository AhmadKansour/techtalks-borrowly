import { useState } from "react";
import { useNavigate } from "react-router-dom";
import GoogleSignInButton from "../components/GoogleSignInButton";
import PasswordStrengthMeter from "../components/PasswordStrengthMeter";
import { useAuth } from "../context/AuthContext";
import { extractApiError } from "../services/api";

export default function Register({ onLogin }) {
  const { register } = useAuth();
  const navigate = useNavigate();

  const [form, setForm] = useState({
    fullName: "",
    email: "",
    phone: "",
    password: "",
    confirmPassword: "",
    website: "",
  });

  const [error, setError] = useState("");
  const [submitting, setSubmitting] = useState(false);

  function handleChange(e) {
    const { name, value } = e.target;

    setForm((previous) => ({
      ...previous,
      [name]: value,
    }));
  }

  async function handleSubmit(e) {
    e.preventDefault();

    const {
      fullName,
      email,
      phone,
      password,
      confirmPassword,
      website,
    } = form;

    if (
      !fullName.trim() ||
      !email.trim() ||
      !phone.trim() ||
      !password ||
      !confirmPassword
    ) {
      setError("Please fill in all required fields.");
      return;
    }

    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) {
      setError("Please enter a valid email address.");
      return;
    }

    // Remove spaces, dashes and parentheses.
    const digits = phone.replace(/[\s()-]/g, "");

    const cleanPhone = digits.startsWith("03")
      ? digits.slice(1)
      : digits;

    // Lebanese mobile numbers: 03, 70, 71, 76, 78, 79, 81.
    if (!/^(?:3\d{6}|(?:70|71|76|78|79|81)\d{6})$/.test(cleanPhone)) {
      setError("Please enter a valid Lebanese mobile number.");
      return;
    }

    if (password.length < 8) {
      setError("Password must contain at least 8 characters.");
      return;
    }

    if (!/[A-Z]/.test(password) || !/[a-z]/.test(password) || !/\d/.test(password)) {
      setError("Password must contain at least one uppercase letter, one lowercase letter, and one digit.");
      return;
    }

    if (password !== confirmPassword) {
      setError("Passwords do not match.");
      return;
    }

    setError("");
    setSubmitting(true);

    try {
      const response = await register({
        fullName: fullName.trim(),
        email: email.trim(),
        phoneNumber: `961${cleanPhone}`,
        password,
        confirmPassword,
        website,
      });

      navigate("/verify-email", {
        state: {
          email: response.email,
          infoMessage: response.message,
        },
      });
    } catch (err) {
      const parsed = extractApiError(err, "Unable to create your account. Please try again.");
      setError(parsed.message);
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form className="auth-card" onSubmit={handleSubmit} noValidate>
      <h2>Join Borrowly!</h2>
      <p>Create an account to borrow and share student equipment.</p>

      <div className="honeypot-field" aria-hidden="true">
        <label htmlFor="website">Website</label>
        <input
          id="website"
          name="website"
          type="text"
          tabIndex={-1}
          autoComplete="off"
          value={form.website}
          onChange={handleChange}
        />
      </div>

      <label htmlFor="fullName">Full name</label>
      <input
        id="fullName"
        name="fullName"
        type="text"
        placeholder="Enter your full name"
        autoComplete="name"
        value={form.fullName}
        onChange={handleChange}
      />

      <label htmlFor="registerEmail">Email address</label>
      <input
        id="registerEmail"
        name="email"
        type="email"
        placeholder="Enter your email"
        autoComplete="email"
        value={form.email}
        onChange={handleChange}
      />

      <label htmlFor="phone">Phone number</label>
      <div className="phone-input-group">
        <span className="phone-prefix">+961</span>
        <input
          id="phone"
          name="phone"
          type="tel"
          inputMode="tel"
          placeholder="70 123 456"
          autoComplete="tel-national"
          value={form.phone}
          onChange={handleChange}
        />
      </div>

      <label htmlFor="registerPassword">Password</label>
      <input
        id="registerPassword"
        name="password"
        type="password"
        placeholder="Min 8 chars (upper, lower, number)"
        autoComplete="new-password"
        value={form.password}
        onChange={handleChange}
      />

      <PasswordStrengthMeter password={form.password} />

      <label htmlFor="confirmPassword">Confirm password</label>
      <input
        id="confirmPassword"
        name="confirmPassword"
        type="password"
        placeholder="Confirm your password"
        autoComplete="new-password"
        value={form.confirmPassword}
        onChange={handleChange}
      />

      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}

      <button type="submit" className="login-button" disabled={submitting}>
        {submitting ? "Creating Account..." : "Create Account"}
      </button>

      <GoogleSignInButton text="signup_with" onError={setError} />

      <p className="register-text">
        Already have an account?{" "}
        <a
          href="#login"
          onClick={(e) => {
            e.preventDefault();
            onLogin();
          }}
        >
          Log In
        </a>
      </p>
    </form>
  );
}
