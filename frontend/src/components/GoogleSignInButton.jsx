import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import api, { extractApiError } from "../services/api";

export default function GoogleSignInButton({ text = "continue_with", onError }) {
  const { loginWithGoogle } = useAuth();
  const navigate = useNavigate();

  const buttonContainerRef = useRef(null);
  const [providerConfig, setProviderConfig] = useState({
    loaded: false,
    googleEnabled: false,
    googleClientId: null,
  });
  const [busy, setBusy] = useState(false);
  const [showSetupHelp, setShowSetupHelp] = useState(false);

  useEffect(() => {
    let active = true;

    api.get("/auth/providers")
      .then((res) => {
        if (!active) return;
        setProviderConfig({
          loaded: true,
          googleEnabled: Boolean(res.data?.googleEnabled && res.data?.googleClientId),
          googleClientId: res.data?.googleClientId || null,
        });
      })
      .catch(() => {
        if (active) {
          setProviderConfig({ loaded: true, googleEnabled: false, googleClientId: null });
        }
      });

    return () => {
      active = false;
    };
  }, []);

  useEffect(() => {
    if (!providerConfig.googleEnabled || !providerConfig.googleClientId || !buttonContainerRef.current) {
      return;
    }

    let cancelled = false;

    async function handleCredentialResponse(response) {
      if (!response?.credential || cancelled) return;
      setBusy(true);
      onError?.("");
      try {
        const authRes = await loginWithGoogle(response.credential);
        if (authRes.user?.role === "Admin") {
          navigate("/admin", { replace: true });
        } else {
          navigate("/profile", { replace: true });
        }
      } catch (err) {
        const parsed = extractApiError(err, "Google sign-in failed. Please try again.");
        onError?.(parsed.message);
      } finally {
        if (!cancelled) setBusy(false);
      }
    }

    function renderButton() {
      if (cancelled || !window.google?.accounts?.id || !buttonContainerRef.current) return;

      window.google.accounts.id.initialize({
        client_id: providerConfig.googleClientId,
        callback: handleCredentialResponse,
      });

      buttonContainerRef.current.innerHTML = "";
      window.google.accounts.id.renderButton(buttonContainerRef.current, {
        theme: "outline",
        size: "large",
        text,
        width: 360,
        shape: "rectangular",
      });
    }

    if (window.google?.accounts?.id) {
      renderButton();
      return () => {
        cancelled = true;
      };
    }

    const existingScript = document.querySelector('script[src="https://accounts.google.com/gsi/client"]');
    if (existingScript) {
      existingScript.addEventListener("load", renderButton);
      return () => {
        cancelled = true;
        existingScript.removeEventListener("load", renderButton);
      };
    }

    const script = document.createElement("script");
    script.src = "https://accounts.google.com/gsi/client";
    script.async = true;
    script.defer = true;
    script.onload = renderButton;
    document.head.appendChild(script);

    return () => {
      cancelled = true;
      script.onload = null;
    };
  }, [providerConfig, loginWithGoogle, navigate, text, onError]);

  if (!providerConfig.loaded) {
    return null;
  }

  const label = text === "signup_with" ? "Sign up with Google" : "Continue with Google";

  return (
    <div className="oauth-section">
      <div className="oauth-divider">
        <span>or</span>
      </div>

      {providerConfig.googleEnabled ? (
        <div className="google-btn-wrapper">
          <div ref={buttonContainerRef} />
          {busy && (
            <p className="muted-text" style={{ textAlign: "center", marginTop: "6px" }}>
              Signing in with Google...
            </p>
          )}
        </div>
      ) : (
        <>
          <button
            type="button"
            className="google-fallback-button"
            onClick={() => setShowSetupHelp((prev) => !prev)}
          >
            <svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true">
              <path
                fill="#4285F4"
                d="M23.745 12.27c0-.7-.06-1.4-.19-2.07H12v4.51h6.6c-.29 1.52-1.14 2.82-2.4 3.68v3.05h3.88c2.27-2.09 3.665-5.17 3.665-9.17Z"
              />
              <path
                fill="#34A853"
                d="M12 24c3.3 0 6.08-1.09 8.105-2.96l-3.88-3.05c-1.09.73-2.48 1.16-4.225 1.16-3.24 0-5.99-2.19-6.97-5.13H1.02v3.14C3.03 21.14 7.21 24 12 24Z"
              />
              <path
                fill="#FBBC05"
                d="M5.03 14.02A7.18 7.18 0 0 1 4.65 12c0-.7.13-1.38.38-2.02V6.84H1.02A11.98 11.98 0 0 0 0 12c0 1.93.46 3.76 1.02 5.16l4.01-3.14Z"
              />
              <path
                fill="#EA4335"
                d="M12 4.75c1.8 0 3.41.62 4.68 1.83l3.51-3.51C18.07 1.19 15.3 0 12 0 7.21 0 3.03 2.86 1.02 6.84l4.01 3.14C6.01 6.94 8.76 4.75 12 4.75Z"
              />
            </svg>
            <span>{label}</span>
          </button>

          {showSetupHelp && (
            <div className="oauth-setup-help" role="note">
              <strong>Google OAuth Client ID required</strong>
              <p>
                To activate Google Sign-In, create a Web OAuth Client ID in{" "}
                <a
                  href="https://console.cloud.google.com/apis/credentials"
                  target="_blank"
                  rel="noreferrer"
                >
                  Google Cloud Console
                </a>{" "}
                (add <code>http://localhost:5173</code> as an Authorized JavaScript origin), set{" "}
                <code>GOOGLE_CLIENT_ID</code> in your root <code>.env</code> file, and restart the backend API.
              </p>
            </div>
          )}
        </>
      )}
    </div>
  );
}
