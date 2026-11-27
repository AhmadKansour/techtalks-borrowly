import axios from "axios";

const AUTH_STORAGE_KEY = "borrowly_auth_session";

function resolveApiBaseUrl() {
  const configured = import.meta.env.VITE_API_BASE_URL?.trim();
  if (!configured) {
    return "/api";
  }

  return configured.endsWith("/api")
    ? configured
    : `${configured.replace(/\/+$/, "")}/api`;
}

export function getStoredSession() {
  try {
    const raw = localStorage.getItem(AUTH_STORAGE_KEY);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

export function setStoredSession(session) {
  if (!session) {
    localStorage.removeItem(AUTH_STORAGE_KEY);
    return;
  }
  localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session));
}

export function clearStoredSession() {
  localStorage.removeItem(AUTH_STORAGE_KEY);
}

export function extractApiError(error, fallbackMessage = "Something went wrong. Please try again.") {
  const data = error?.response?.data;
  if (data && typeof data === "object") {
    return {
      message: data.message || fallbackMessage,
      code: data.code || "UNKNOWN_ERROR",
      statusCode: error?.response?.status || data.statusCode || 500,
    };
  }

  return {
    message: error?.message || fallbackMessage,
    code: "NETWORK_ERROR",
    statusCode: error?.response?.status || 0,
  };
}

let onSessionExpiredCallback = null;
export function registerSessionExpiredHandler(callback) {
  onSessionExpiredCallback = callback;
}

const api = axios.create({
  baseURL: resolveApiBaseUrl(),
  headers: {
    "Content-Type": "application/json",
  },
});

api.interceptors.request.use((config) => {
  const session = getStoredSession();
  if (session?.accessToken) {
    config.headers.Authorization = `Bearer ${session.accessToken}`;
  }
  return config;
});

let onSessionRefreshedCallback = null;

export function registerSessionRefreshedHandler(callback) {
  onSessionRefreshedCallback = callback;
}

let refreshPromise = null;

api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;
    const status = error.response?.status;

    const isAuthEndpoint =
      originalRequest?.url?.includes("/auth/login") ||
      originalRequest?.url?.includes("/auth/register") ||
      originalRequest?.url?.includes("/auth/refresh") ||
      originalRequest?.url?.includes("/auth/verify-email");

    if (status === 401 && !originalRequest?._retry && !isAuthEndpoint) {
      const currentSession = getStoredSession();
      if (!currentSession?.refreshToken) {
        clearStoredSession();
        onSessionExpiredCallback?.();
        return Promise.reject(error);
      }

      originalRequest._retry = true;

      try {
        if (!refreshPromise) {
          refreshPromise = axios
            .post(`${resolveApiBaseUrl()}/auth/refresh`, {
              refreshToken: currentSession.refreshToken,
            })
            .then((res) => {
              if (getStoredSession()?.refreshToken !== currentSession.refreshToken) {
                throw new Error("Session changed during refresh.");
              }
              setStoredSession(res.data);
              onSessionRefreshedCallback?.(res.data);
              return res.data;
            })
            .finally(() => {
              refreshPromise = null;
            });
        }

        const refreshed = await refreshPromise;
        originalRequest.headers.Authorization = `Bearer ${refreshed.accessToken}`;
        return api(originalRequest);
      } catch (refreshError) {
        if (getStoredSession()?.refreshToken === currentSession.refreshToken) {
          clearStoredSession();
          onSessionExpiredCallback?.();
        }
        return Promise.reject(refreshError);
      }
    }

    return Promise.reject(error);
  }
);

export default api;
