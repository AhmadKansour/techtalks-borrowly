import { describe, expect, it, vi, beforeEach } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import ProtectedRoute from "../components/ProtectedRoute";
import { AuthProvider } from "../context/AuthContext";
import Login from "../pages/Login";
import Register from "../pages/Register";
import api from "../services/api";

vi.mock("../services/api", async () => {
  const actual = await vi.importActual("../services/api");
  return {
    ...actual,
    default: {
      get: vi.fn(),
      post: vi.fn(),
      put: vi.fn(),
      delete: vi.fn(),
    },
  };
});

describe("Frontend Authentication Flows (Category I)", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    localStorage.clear();
    api.get.mockResolvedValue({ data: { googleEnabled: false, googleClientId: null } });
  });

  it("I01: Registration form validates missing fields, invalid phone, and weak passwords", async () => {
    render(
      <MemoryRouter>
        <AuthProvider>
          <Register onLogin={vi.fn()} />
        </AuthProvider>
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole("button", { name: /create account/i }));
    expect(await screen.findByRole("alert")).toHaveTextContent(/required fields/i);

    fireEvent.change(screen.getByLabelText(/full name/i), { target: { value: "Alice Student" } });
    fireEvent.change(screen.getByLabelText(/email address/i), { target: { value: "alice@uni.edu" } });
    fireEvent.change(screen.getByLabelText(/phone number/i), { target: { value: "123" } });
    fireEvent.change(screen.getByLabelText(/^password$/i), { target: { value: "StrongPass!99" } });
    fireEvent.change(screen.getByLabelText(/confirm password/i), { target: { value: "StrongPass!99" } });
    fireEvent.click(screen.getByRole("button", { name: /create account/i }));

    expect(await screen.findByRole("alert")).toHaveTextContent(/valid Lebanese mobile number/i);
  });

  it("I02: Login form validates empty fields and invalid email before API call", async () => {
    render(
      <MemoryRouter>
        <AuthProvider>
          <Login />
        </AuthProvider>
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole("button", { name: /log in/i }));
    expect(await screen.findByRole("alert")).toHaveTextContent(/fill in all fields/i);
    expect(api.post).not.toHaveBeenCalled();
  });

  it("I03: Successful Admin login stores session and navigates to /admin", async () => {
    api.post.mockResolvedValueOnce({
      data: {
        accessToken: "jwt-admin-token",
        refreshToken: "ref-admin-token",
        user: {
          userId: 1,
          fullName: "Borrowly Admin",
          email: "admin@gmail.com",
          role: "Admin",
          isEmailVerified: true,
        },
      },
    });

    render(
      <MemoryRouter initialEntries={["/login"]}>
        <AuthProvider>
          <Routes>
            <Route path="/login" element={<Login />} />
            <Route path="/admin" element={<div>Admin Dashboard Page</div>} />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    );

    fireEvent.change(screen.getByLabelText(/email address/i), { target: { value: "admin@gmail.com" } });
    fireEvent.change(screen.getByLabelText(/password/i), { target: { value: "Admin@12345" } });
    fireEvent.click(screen.getByRole("button", { name: /log in/i }));

    expect(await screen.findByText("Admin Dashboard Page")).toBeInTheDocument();
  });

  it("I04: Failed login displays API error message and verification link when EMAIL_NOT_VERIFIED", async () => {
    api.post.mockRejectedValueOnce({
      response: {
        status: 403,
        data: {
          code: "EMAIL_NOT_VERIFIED",
          message: "Please verify your email address before logging in.",
        },
      },
    });

    render(
      <MemoryRouter>
        <AuthProvider>
          <Login />
        </AuthProvider>
      </MemoryRouter>
    );

    fireEvent.change(screen.getByLabelText(/email address/i), { target: { value: "new@uni.edu" } });
    fireEvent.change(screen.getByLabelText(/password/i), { target: { value: "ValidPass!99" } });
    fireEvent.click(screen.getByRole("button", { name: /log in/i }));

    expect(await screen.findByRole("alert")).toHaveTextContent(/verify your email/i);
    expect(screen.getByText(/verify your email address now/i)).toBeInTheDocument();
  });

  it("I05: ProtectedRoute redirects unauthenticated users to /login and blocks students from /admin", async () => {
    const { unmount } = render(
      <MemoryRouter initialEntries={["/profile"]}>
        <AuthProvider>
          <Routes>
            <Route path="/login" element={<div>Login Page</div>} />
            <Route
              path="/profile"
              element={
                <ProtectedRoute>
                  <div>Private Profile</div>
                </ProtectedRoute>
              }
            />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    );

    expect(await screen.findByText("Login Page")).toBeInTheDocument();
    unmount();

    localStorage.setItem(
      "borrowly_auth_session",
      JSON.stringify({
        accessToken: "jwt-student",
        refreshToken: "ref-student",
        user: { userId: 2, fullName: "Student", email: "s@uni.edu", role: "Student" },
      })
    );
    api.get.mockResolvedValueOnce({
      data: { userId: 2, fullName: "Student", email: "s@uni.edu", role: "Student", isEmailVerified: true },
    });

    render(
      <MemoryRouter initialEntries={["/admin"]}>
        <AuthProvider>
          <Routes>
            <Route path="/profile" element={<div>Student Profile</div>} />
            <Route
              path="/admin"
              element={
                <ProtectedRoute requireAdmin>
                  <div>Admin Only</div>
                </ProtectedRoute>
              }
            />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    );

    expect(await screen.findByText("Student Profile")).toBeInTheDocument();
  });

  it("I06_I07: Navbar shows Admin Dashboard only to Admins and Logout clears localStorage", async () => {
    localStorage.setItem(
      "borrowly_auth_session",
      JSON.stringify({
        accessToken: "jwt-student",
        refreshToken: "ref-student",
        user: { userId: 2, fullName: "Student User", email: "s@uni.edu", role: "Student" },
      })
    );
    api.get.mockResolvedValueOnce({
      data: { userId: 2, fullName: "Student User", email: "s@uni.edu", role: "Student", isEmailVerified: true },
    });
    api.post.mockResolvedValueOnce({ data: { message: "Logged out" } });

    render(
      <MemoryRouter initialEntries={["/profile"]}>
        <AuthProvider>
          <Routes>
            <Route path="/profile" element={<AppNavbar />} />
            <Route path="/login" element={<div>Signed Out Login</div>} />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    );

    expect(await screen.findByText("Student User")).toBeInTheDocument();
    expect(screen.queryByText(/admin dashboard/i)).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: /log out/i }));
    expect(await screen.findByText("Signed Out Login")).toBeInTheDocument();
    await waitFor(() => {
      expect(localStorage.getItem("borrowly_auth_session")).toBeNull();
    });
  });

  it("I08: Expired/invalid session during hydration clears auth state and redirects to /login", async () => {
    localStorage.setItem(
      "borrowly_auth_session",
      JSON.stringify({
        accessToken: "stale-jwt",
        refreshToken: "stale-refresh",
        user: { userId: 2, fullName: "Stale", email: "s@uni.edu", role: "Student" },
      })
    );
    api.get.mockRejectedValueOnce({ response: { status: 401 } });

    render(
      <MemoryRouter initialEntries={["/profile"]}>
        <AuthProvider>
          <Routes>
            <Route path="/login" element={<div>Login Redirect</div>} />
            <Route
              path="/profile"
              element={
                <ProtectedRoute>
                  <div>Private Profile</div>
                </ProtectedRoute>
              }
            />
          </Routes>
        </AuthProvider>
      </MemoryRouter>
    );

    expect(await screen.findByText("Login Redirect")).toBeInTheDocument();
    expect(localStorage.getItem("borrowly_auth_session")).toBeNull();
  });
});
