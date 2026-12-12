import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom";
import "./App.css";
import "./styles/appPages.css";
import ProtectedRoute from "./components/ProtectedRoute";
import { AuthProvider, useAuth } from "./context/AuthContext";
import AdminDashboard from "./pages/AdminDashboard";
import OutgoingRequests from "./pages/OutgoingRequests";
import IncomingRequests from "./pages/IncomingRequests";
import ForgotPassword from "./pages/ForgotPassword";
import Login from "./pages/Login";
import Notifications from "./pages/Notifications";
import Profile from "./pages/Profile";
import VerifyEmail from "./pages/VerifyEmail";

function HomeRedirect() {
  const { isAuthenticated, isAdmin, initializing } = useAuth();

  if (initializing) {
    return (
      <div className="page-loading">
        <p>Loading Borrowly...</p>
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  return <Navigate to={isAdmin ? "/admin" : "/profile"} replace />;
}

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<HomeRedirect />} />
          <Route path="/login" element={<Login initialMode="login" />} />
          <Route path="/register" element={<Login initialMode="register" />} />
          <Route path="/verify-email" element={<VerifyEmail />} />
          <Route path="/forgot-password" element={<ForgotPassword />} />
          <Route
            path="/profile"
            element={
              <ProtectedRoute>
                <Profile />
              </ProtectedRoute>
            }
          />
          <Route
            path="/notifications"
            element={
              <ProtectedRoute>
                <Notifications />
              </ProtectedRoute>
            }
          />
          <Route
            path="/admin"
            element={
              <ProtectedRoute requireAdmin>
                <AdminDashboard />
              </ProtectedRoute>
            }
          />
          <Route
  path="/equipment"
  element={
    <ProtectedRoute requireStudent>
      <EquipmentBrowse />
    </ProtectedRoute>
  }
/>

<Route
  path="/equipment/create"
  element={
    <ProtectedRoute requireStudent>
      <CreateEquipment />
    </ProtectedRoute>
  }
/>

<Route
  path="/equipment/:id"
  element={
    <ProtectedRoute requireStudent>
      <EquipmentDetails />
    </ProtectedRoute>
  }
/>
          <Route
            path="/borrowing/outgoing"
            element={
              <ProtectedRoute requireStudent>
                <OutgoingRequests connected />
              </ProtectedRoute>
            }
          />
          <Route
            path="/borrowing/incoming"
            element={
              <ProtectedRoute requireStudent>
                <IncomingRequests connected />
              </ProtectedRoute>
            }
          />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </AuthProvider>
  );
}
import EquipmentBrowse from "./pages/EquipmentBrowse";
import CreateEquipment from "./pages/CreateEquipment";
import EquipmentDetails from "./pages/EquipmentDetails";
import "./styles/equipment.css";
