
import { useState } from "react";

const universities = [
  "Lebanese University (LU)",
  "American University of Beirut (AUB)",
  "Lebanese American University (LAU)",
  "Saint Joseph University (USJ)",
  "Beirut Arab University (BAU)",
  "University of Balamand (UOB)",
  "Notre Dame University (NDU)",
  "Holy Spirit University of Kaslik (USEK)",
  "American University of Science and Technology (AUST)",
  "Lebanese International University (LIU)",
  "Antonine University (UA)",
  "Haigazian University",
  "Other",
];

export default function Register({ onLogin }) {
  const [form, setForm] = useState({
    fullName: "",
    email: "",
    phone: "",
    university: "",
    otherUniversity: "",
    password: "",
    confirmPassword: "",
  });

  const [error, setError] = useState("");

  function handleChange(e) {
    const { name, value } = e.target;

    setForm((previous) => ({
      ...previous,
      [name]: value,
    }));
  }

  function handleSubmit(e) {
    e.preventDefault();

    const {
      fullName,
      email,
      phone,
      university,
      otherUniversity,
      password,
      confirmPassword,
    } = form;

    if (
      !fullName.trim() ||
      !email.trim() ||
      !phone.trim() ||
      !university ||
      (university === "Other" && !otherUniversity.trim()) ||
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

    // Lebanese mobile numbers: 03, 70, 71, 76, 78, 79, 81
    // Accept 03 locally or 3 after +961.
    if (!/^(?:3\d{6}|(?:70|71|76|78|79|81)\d{6})$/.test(cleanPhone)) {
      setError("Please enter a valid Lebanese mobile number.");
      return;
    }

    if (password.length < 8) {
      setError("Password must contain at least 8 characters.");
      return;
    }

    if (password !== confirmPassword) {
      setError("Passwords do not match.");
      return;
    }

    setError("");

    const selectedUniversity =
      university === "Other" ? otherUniversity.trim() : university;

    // Prepared for future backend integration.
    const registrationData = {
      fullName: fullName.trim(),
      email: email.trim(),
      phone: `+961${cleanPhone}`,
      university: selectedUniversity,
      password,
    };

    // Never log passwords or registrationData to the console.
    alert("Registration form validated! API connection coming soon.");
  }

  return (
    <form className="auth-card" onSubmit={handleSubmit} noValidate>
      <h2>Join Borrowly!</h2>
      <p>Create an account to borrow and share student equipment.</p>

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

      <label htmlFor="university">University</label>
      <select
        id="university"
        name="university"
        value={form.university}
        onChange={handleChange}
      >
        <option value="">Select your university</option>
        {universities.map((university) => (
          <option key={university} value={university}>
            {university}
          </option>
        ))}
      </select>

      {form.university === "Other" && (
        <>
          <label htmlFor="otherUniversity">
            Enter your university
          </label>
          <input
            id="otherUniversity"
            name="otherUniversity"
            type="text"
            placeholder="University name"
            value={form.otherUniversity}
            onChange={handleChange}
          />
        </>
      )}

      <label htmlFor="registerPassword">Password</label>
      <input
        id="registerPassword"
        name="password"
        type="password"
        placeholder="Create a password"
        autoComplete="new-password"
        value={form.password}
        onChange={handleChange}
      />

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

      {error && <p className="error" role="alert">{error}</p>}

      <button type="submit" className="login-button">
        Create Account
      </button>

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
