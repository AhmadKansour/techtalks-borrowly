# Borrowly Frontend Architecture

**Stack:** React 19, Vite 8, React Router DOM, Axios, Vitest + React Testing Library

---

## 1. Visual Theme & Design Preservation

Borrowly's brand identity is defined in [App.css](../../frontend/src/App.css) using three core CSS variables:
- `--forest: #243b35` (Primary dark green branding & navbar)
- `--cream: #f6f4ee` (Warm light surface background)
- `--amber: #e8a44c` (Primary CTA buttons, badges & accents)

All authenticated views ([Profile.jsx](../../frontend/src/pages/Profile.jsx), [AdminDashboard.jsx](../../frontend/src/pages/AdminDashboard.jsx), [VerifyEmail.jsx](../../frontend/src/pages/VerifyEmail.jsx), [ForgotPassword.jsx](../../frontend/src/pages/ForgotPassword.jsx)) and [AppNavbar.jsx](../../frontend/src/components/AppNavbar.jsx) share this exact palette via [appPages.css](../../frontend/src/styles/appPages.css) without modifying `App.css` or `index.css`.

---

## 2. Routing & Access Control

Defined in [App.jsx](../../frontend/src/App.jsx) using [ProtectedRoute.jsx](../../frontend/src/components/ProtectedRoute.jsx):

| Route | Access | Component | Behavior |
| --- | --- | --- | --- |
| `/` | Public | `HomeRedirect` | Redirects Admins to `/admin`, Students to `/profile`, anonymous users to `/login` |
| `/login` | Public | `Login` | Email/password login, Forgot Password link, Google Sign-In |
| `/register` | Public | `Login (register mode)` -> `Register` | Student signup with Lebanese phone validation, strength meter, honeypot, Google Sign-Up |
| `/verify-email` | Public | `VerifyEmail` | 6-digit OTP verification + cooldown-aware resend |
| `/forgot-password` | Public | `ForgotPassword` | 3-step recovery: Request OTP -> Verify OTP -> Reset & Confirm Password |
| `/profile` | Authenticated | `Profile` | Account summary, profile edit, password change/setup, active device sessions revocation |
| `/admin` | `Role === "Admin"` | `AdminDashboard` | KPI stats, search/filter/pagination, user creation, role assignment, block/unblock, soft delete |

---

## 3. Token Lifecycle & Single-Flight Refresh (`api.js`)

[api.js](../../frontend/src/services/api.js) wraps Axios with two critical patterns:
1. **Request Interceptor:** Automatically attaches `Authorization: Bearer <accessToken>` from `localStorage` (`borrowly_auth_session`).
2. **Single-Flight Response Interceptor (`401` Handling):** Because Borrowly enforces **Refresh Token Rotation** on the backend, two concurrent `401` API calls firing separate `/api/auth/refresh` requests would trigger `TOKEN_REUSE_DETECTED`! `api.js` shares a single in-flight `refreshPromise` across concurrent `401` responses, updates stored tokens once, and retries all queued requests cleanly. If refresh fails, it clears storage and notifies `AuthContext` to redirect to `/login`.

---

## 4. Google Identity Services Integration (`GoogleSignInButton.jsx`)

- Queries `GET /api/auth/providers` on mount so the frontend never duplicates OAuth secrets.
- When `googleEnabled` is `true`, dynamically loads `https://accounts.google.com/gsi/client`, renders the official Google button, and posts `response.credential` to `POST /api/auth/google`.
- When `GOOGLE_CLIENT_ID` is not yet configured in `.env`, renders an interactive fallback button displaying exact Google Cloud Console setup steps.

---

## 5. Automated Frontend Tests

Located in [AuthFlows.test.jsx](../../frontend/src/__tests__/AuthFlows.test.jsx) (7 test suites running under `vitest` + `jsdom`):
- Registration & login client-side validation
- Successful Admin login navigation to `/admin`
- `EMAIL_NOT_VERIFIED` error handling & verification link rendering
- `ProtectedRoute` redirects for anonymous & non-admin users
- `AppNavbar` role-based link visibility & logout storage cleanup
- Session hydration failure (`401`) cleanup & redirect
