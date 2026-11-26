export default function PasswordStrengthMeter({ password }) {
  if (!password) {
    return null;
  }

  const checks = [
    { label: "8+ characters", ok: password.length >= 8 },
    { label: "Uppercase", ok: /[A-Z]/.test(password) },
    { label: "Lowercase", ok: /[a-z]/.test(password) },
    { label: "Number", ok: /\d/.test(password) },
  ];

  const passedCount = checks.filter((c) => c.ok).length;
  const level = passedCount <= 2 ? "Weak" : passedCount === 3 ? "Medium" : "Strong";

  return (
    <div className="password-strength" aria-live="polite">
      <div className="strength-bar-track">
        <div
          className={`strength-bar-fill strength-${level.toLowerCase()}`}
          style={{ width: `${(passedCount / checks.length) * 100}%` }}
        />
      </div>
      <div className="strength-meta">
        <span>Strength: <strong>{level}</strong></span>
        <span className="strength-checks">
          {checks.map((c) => (
            <span key={c.label} className={c.ok ? "check-ok" : "check-missing"}>
              {c.ok ? "✓" : "•"} {c.label}
            </span>
          ))}
        </span>
      </div>
    </div>
  );
}
