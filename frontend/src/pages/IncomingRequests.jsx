import { Link } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import BorrowingRequestCard from "../components/BorrowingRequestCard";

export default function IncomingRequests({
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
            <h1>Incoming Borrowing Requests</h1>
            <p>
              Manage borrowing requests for your equipment.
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
          <p role="status">
            Loading incoming borrowing requests...
          </p>
        ) : error ? (
          <p role="alert" className="equipment-error">
            {error}
          </p>
        ) : !connected ? (
          <div className="borrowing-empty-state">
            <h2>Incoming requests unavailable</h2>
            <p>
              Incoming borrowing requests are not yet
              connected to the server.
            </p>
          </div>
        ) : requests.length === 0 ? (
          <div className="borrowing-empty-state">
            <h2>No incoming borrowing requests yet</h2>
            <p>
              Requests from students who want to borrow
              your equipment will appear here.
            </p>
          </div>
        ) : (
          <div className="borrowing-request-list">
            {requests.map(request => (
              <BorrowingRequestCard
                key={request.requestId}
                request={request}
                direction="incoming"
              />
            ))}
          </div>
        )}
      </main>
    </>
  );
}