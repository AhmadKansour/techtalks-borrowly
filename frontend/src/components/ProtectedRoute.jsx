import { Navigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";

export default function ProtectedRoute({ children, requireAdmin = false, requireStudent = false }) {
  const { user, isAuthenticated, isAdmin, initializing } = useAuth();

  if (initializing) {
    return (
      <div className="page-loading">
        <p>Loading your Borrowly session...</p>
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  if (requireAdmin && !isAdmin) {
    return <Navigate to="/profile" replace />;
  }

  if (requireStudent && user?.role !== "Student") {
    return <Navigate to={isAdmin ? "/admin" : "/profile"} replace />;
  }

  return children;
}
