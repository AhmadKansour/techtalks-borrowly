import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react";
import api, {
  clearStoredSession,
  getStoredSession,
  registerSessionExpiredHandler,
  registerSessionRefreshedHandler,
  setStoredSession,
} from "../services/api";

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [session, setSession] = useState(() => getStoredSession());
  const [initializing, setInitializing] = useState(true);

  const forceClearAuth = useCallback(() => {
    clearStoredSession();
    setSession(null);
  }, []);

  useEffect(() => {
    registerSessionExpiredHandler(forceClearAuth);
    registerSessionRefreshedHandler(setSession);
    return () => {
      registerSessionExpiredHandler(null);
      registerSessionRefreshedHandler(null);
    };
  }, [forceClearAuth]);

  useEffect(() => {
    let active = true;

    async function hydrateSession() {
      const existing = getStoredSession();
      if (!existing?.accessToken) {
        if (active) setInitializing(false);
        return;
      }

      try {
        const res = await api.get("/profile");
        if (!active) return;

        const latest = getStoredSession();
        if (!latest || latest.user?.userId !== existing.user?.userId) return;
        const updated = {
          ...latest,
          user: {
            userId: res.data.userId,
            fullName: res.data.fullName,
            email: res.data.email,
            phoneNumber: res.data.phoneNumber,
            role: res.data.role,
            isEmailVerified: res.data.isEmailVerified,
            authProvider: res.data.authProvider,
            hasPassword: res.data.hasPassword,
          },
        };
        setStoredSession(updated);
        setSession(updated);
      } catch {
        if (active) {
          clearStoredSession();
          setSession(null);
        }
      } finally {
        if (active) setInitializing(false);
      }
    }

    hydrateSession();
    return () => {
      active = false;
    };
  }, []);

  const login = useCallback(async (email, password) => {
    const res = await api.post("/auth/login", { email, password });
    setStoredSession(res.data);
    setSession(res.data);
    return res.data;
  }, []);

  const loginWithGoogle = useCallback(async (idToken) => {
    const res = await api.post("/auth/google", { idToken });
    setStoredSession(res.data);
    setSession(res.data);
    return res.data;
  }, []);

  const register = useCallback(async (payload) => {
    const res = await api.post("/auth/register", payload);
    return res.data;
  }, []);

  const verifyEmail = useCallback(async (email, code) => {
    const res = await api.post("/auth/verify-email", { email, code });
    return res.data;
  }, []);

  const resendVerification = useCallback(async (email) => {
    const res = await api.post("/auth/resend-verification", { email });
    return res.data;
  }, []);

  const forgotPassword = useCallback(async (email) => {
    const res = await api.post("/auth/forgot-password", { email });
    return res.data;
  }, []);

  const verifyResetCode = useCallback(async (email, code) => {
    const res = await api.post("/auth/verify-reset-code", { email, code });
    return res.data;
  }, []);

  const resetPassword = useCallback(async (payload) => {
    const res = await api.post("/auth/reset-password", payload);
    return res.data;
  }, []);

  const logout = useCallback(async () => {
    const current = getStoredSession();
    try {
      await api.post("/auth/logout", {
        refreshToken: current?.refreshToken || null,
      });
    } catch {
      // Ignore logout network failures and clear client session regardless.
    } finally {
      forceClearAuth();
    }
  }, [forceClearAuth]);

  const logoutAll = useCallback(async () => {
    try {
      await api.post("/auth/logout-all");
    } finally {
      forceClearAuth();
    }
  }, [forceClearAuth]);

  const updateUserSnapshot = useCallback((profileData) => {
    setSession((prev) => {
      const latest = getStoredSession();
      if (!prev || !latest || latest.user?.userId !== prev.user?.userId) return prev;
      const next = {
        ...latest,
        user: {
          ...latest.user,
          fullName: profileData.fullName,
          phoneNumber: profileData.phoneNumber,
          role: profileData.role ?? prev.user.role,
          isEmailVerified: profileData.isEmailVerified ?? prev.user.isEmailVerified,
          authProvider: profileData.authProvider ?? prev.user.authProvider,
          hasPassword: profileData.hasPassword ?? prev.user.hasPassword,
        },
      };
      setStoredSession(next);
      return next;
    });
  }, []);

  const value = useMemo(
    () => ({
      session,
      user: session?.user ?? null,
      isAuthenticated: Boolean(session?.accessToken && session?.user),
      isAdmin: session?.user?.role === "Admin",
      initializing,
      login,
      loginWithGoogle,
      register,
      verifyEmail,
      resendVerification,
      forgotPassword,
      verifyResetCode,
      resetPassword,
      logout,
      logoutAll,
      updateUserSnapshot,
      forceClearAuth,
    }),
    [
      session,
      initializing,
      login,
      loginWithGoogle,
      register,
      verifyEmail,
      resendVerification,
      forgotPassword,
      verifyResetCode,
      resetPassword,
      logout,
      logoutAll,
      updateUserSnapshot,
      forceClearAuth,
    ]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) {
    throw new Error("useAuth must be used inside AuthProvider.");
  }
  return ctx;
}
