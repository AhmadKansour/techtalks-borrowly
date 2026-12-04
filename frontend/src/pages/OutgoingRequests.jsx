import { Link } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import BorrowingRequestCard from "../components/BorrowingRequestCard";

export default function OutgoingRequests({
  requests = [],
  loading = false,
  error = "",
  connected = false
}) {
  return (
    <>
      <AppNavbar />

      <main className="equipment-page">
        <div className="equipment-header">
          <div>
            <h1>My Borrowing Requests</h1>
            <p>
              Track the equipment you have requested to borrow.
            </p>
          </div>

          <Link
            to="/equipment"
            className="equipment-primary-button"
          >
            Browse Equipment
          </Link>
        </div>

        {loading ? (
          <p role="status">Loading borrowing requests...</p>
        ) : error ? (
          <p role="alert" className="equipment-error">
            {error}
          </p>
        ) : !connected ? (
          <div className="borrowing-empty-state">
            <h2>Borrowing requests unavailable</h2>
            <p>
              Request tracking is not yet connected to the server.
            </p>
          </div>
        ) : requests.length === 0 ? (
          <div className="borrowing-empty-state">
            <h2>No borrowing requests yet</h2>
            <p>
              Browse available equipment to make your first request.
            </p>

            <Link
              to="/equipment"
              className="equipment-primary-button"
            >
              Browse Equipment
            </Link>
          </div>
        ) : (
          <div className="borrowing-request-list">
            {requests.map(request => (
              <BorrowingRequestCard
                key={request.requestId}
                request={request}
              />
            ))}
          </div>
        )}
      </main>
    </>
  );
}