import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import api, { extractApiError } from "../services/api";

export default function GoogleSignInButton({ text = "continue_with", onError }) {
  const { loginWithGoogle } = useAuth();
  const navigate = useNavigate();

  const buttonContainerRef = useRef(null);
  const [providerConfig, setProviderConfig] = useState({ loaded: false, googleEnabled: false, googleClientId: null });
  const [busy, setBusy] = useState(false);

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

  return (
    <div className="oauth-section">
      <div className="oauth-divider">
        <span>or</span>
      </div>

      {providerConfig.googleEnabled ? (
        <div className="google-btn-wrapper">
          <div ref={buttonContainerRef} />
          {busy && <p className="muted-text" style={{ textAlign: "center", marginTop: "6px" }}>Signing in with Google...</p>}
        </div>
      ) : (
        <button
          type="button"
          className="secondary-auth-button"
          disabled
          title="Set GOOGLE_CLIENT_ID in .env to enable Google Sign-In"
        >
          Continue with Google (Configure GOOGLE_CLIENT_ID in .env)
        </button>
      )}
    </div>
  );
}
