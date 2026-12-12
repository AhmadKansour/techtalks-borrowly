import { useEffect, useState } from "react";
import { Link, NavLink, useLocation, useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { getUnreadNotificationCount } from "../services/notifications";
import { createNotificationConnection } from "../services/notificationConnection";

export default function AppNavbar() {
  const { user, isAdmin, logout } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [unreadCount, setUnreadCount] = useState(0);

  useEffect(() => {
    if (!user?.userId) return;

    let active = true;
    let requestVersion = 0;

    const refresh = async () => {
      const version = ++requestVersion;

      try {
        const count = await getUnreadNotificationCount();

        if (active && version === requestVersion) {
          setUnreadCount(count);
        }
      } catch {
        // Preserve the last known count on temporary failures.
      }
    };

    const handleChange = () => {
      if (!active) return;
      refresh();
      window.dispatchEvent(
        new CustomEvent("borrowly:notifications-changed")
      );
    };

    refresh();

    const interval = setInterval(refresh, 30000);

    window.addEventListener(
      "borrowly:notifications-read",
      refresh
    );

    window.addEventListener("focus", refresh);

    let connection;

    try {
      connection = createNotificationConnection();

      connection.on("NotificationsChanged", handleChange);
      connection.onreconnected(handleChange);

      connection.start()
        .then(handleChange)
        .catch(() => {
          // Polling remains available as a fallback.
        });
    } catch {
      // Polling remains available as a fallback.
    }

    return () => {
      active = false;
      clearInterval(interval);

      window.removeEventListener(
        "borrowly:notifications-read",
        refresh
      );

      window.removeEventListener("focus", refresh);

      if (connection) {
        connection.stop().catch(() => {});
      }
    };
  }, [user?.userId, location.pathname]);

  async function handleLogout() {
    await logout();
    navigate("/login", { replace: true });
  }

  return (
    <header className="app-navbar">
      <div className="app-navbar-inner">
        <Link to={isAdmin ? "/admin" : "/profile"} className="app-navbar-brand">
          <span className="app-navbar-logo">Borrowly.</span>
          <span className="app-navbar-tagline">Student Equipment</span>
        </Link>

        <nav className="app-navbar-links" aria-label="Primary navigation">
  {user?.role === "Student" && (
            <>
              <NavLink to="/equipment" className="nav-link">
                Browse Equipment
              </NavLink>

              <NavLink
                to="/borrowing/outgoing"
                className="nav-link"
              >
                My Borrowing Requests
              </NavLink>

              <NavLink
                to="/borrowing/incoming"
                className="nav-link"
              >
                Incoming Requests
              </NavLink>
            </>
          )}

  {isAdmin && (
            <Link
              to="/admin"
              className={`nav-link ${location.pathname === "/admin" ? "active" : ""}`}
            >
              Admin Dashboard
            </Link>
          )}
          <Link
            to="/profile"
            className={`nav-link ${location.pathname === "/profile" ? "active" : ""}`}
          >
            My Profile
          </Link>
          <NavLink
            to="/notifications"
            className="nav-link nav-bell-link"
            aria-label={unreadCount > 0 ? `Notifications (${unreadCount} unread)` : "Notifications"}
            title="Notifications"
          >
            <svg
              width="19"
              height="19"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="2"
              strokeLinecap="round"
              strokeLinejoin="round"
              aria-hidden="true"
            >
              <path d="M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9" />
              <path d="M13.73 21a2 2 0 0 1-3.46 0" />
            </svg>
            {unreadCount > 0 && (
              <span className="nav-badge" aria-hidden="true">
                {unreadCount}
              </span>
            )}
          </NavLink>
        </nav>

        <div className="app-navbar-user">
          <div className="user-chip">
            <span className="user-chip-name">{user?.fullName}</span>
            <span className={`role-badge ${isAdmin ? "role-admin" : "role-student"}`}>
              {user?.role}
            </span>
          </div>
          <button type="button" className="logout-button" onClick={handleLogout}>
            Log Out
          </button>
        </div>
      </div>
    </header>
  );
}
