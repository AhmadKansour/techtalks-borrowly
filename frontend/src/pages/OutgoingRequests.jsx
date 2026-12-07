import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import BorrowingChatModal from "../components/BorrowingChatModal";
import BorrowingRequestCard from "../components/BorrowingRequestCard";
import { extractApiError } from "../services/api";
import {
  cancelBorrowingRequest,
  confirmHandover,
  confirmReturn,
  getOutgoingBorrowingRequests,
  openBorrowingDispute,
} from "../services/borrowing";

export default function OutgoingRequests({
  requests: controlledRequests,
  loading: controlledLoading = false,
  error: controlledError = "",
  connected = false,
}) {
  const isControlled = controlledRequests !== undefined || Boolean(controlledError) || controlledLoading;
  const shouldFetch = connected && !isControlled;

  const [fetchedRequests, setFetchedRequests] = useState([]);
  const [fetchLoading, setFetchLoading] = useState(shouldFetch);
  const [fetchError, setFetchError] = useState("");
  const [actionError, setActionError] = useState("");
  const [activeChatRequestId, setActiveChatRequestId] = useState(null);

  useEffect(() => {
    if (!shouldFetch) return;

    let active = true;
    getOutgoingBorrowingRequests()
      .then((data) => {
        if (active) setFetchedRequests(Array.isArray(data) ? data : []);
      })
      .catch((err) => {
        if (active) {
          setFetchError(extractApiError(err, "Unable to retrieve borrowing requests.").message);
        }
      })
      .finally(() => {
        if (active) setFetchLoading(false);
      });

    return () => {
      active = false;
    };
  }, [shouldFetch]);

  async function handleCancelRequest(requestId) {
    setActionError("");
    try {
      const updated = await cancelBorrowingRequest(requestId);
      setFetchedRequests((prev) =>
        prev.map((item) => (item.requestId === requestId ? updated : item))
      );
    } catch (err) {
      setActionError(extractApiError(err, "Unable to cancel borrowing request.").message);
    }
  }

  async function handleConfirmHandover(requestId) {
    setActionError("");
    try {
      const updated = await confirmHandover(requestId);
      setFetchedRequests((prev) =>
        prev.map((item) => (item.requestId === requestId ? updated : item))
      );
    } catch (err) {
      setActionError(extractApiError(err, "Unable to confirm handover.").message);
    }
  }

  async function handleConfirmReturn(requestId) {
    setActionError("");
    try {
      const updated = await confirmReturn(requestId);
      setFetchedRequests((prev) =>
        prev.map((item) => (item.requestId === requestId ? updated : item))
      );
    } catch (err) {
      setActionError(extractApiError(err, "Unable to confirm return.").message);
    }
  }

  async function handleOpenDispute(requestId, reason) {
    setActionError("");
    try {
      const updated = await openBorrowingDispute(requestId, reason);
      setFetchedRequests((prev) =>
        prev.map((item) => (item.requestId === requestId ? updated : item))
      );
    } catch (err) {
      setActionError(extractApiError(err, "Unable to submit dispute.").message);
      return false;
    }
  }

  const requests = controlledRequests ?? fetchedRequests;
  const loading = isControlled ? controlledLoading : fetchLoading;
  const error = controlledError || fetchError;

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

        {actionError && (
          <p role="alert" className="equipment-error">
            {actionError}
          </p>
        )}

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
                onCancelRequest={shouldFetch ? handleCancelRequest : undefined}
                onConfirmHandover={shouldFetch ? handleConfirmHandover : undefined}
                onConfirmReturn={shouldFetch ? handleConfirmReturn : undefined}
                onOpenDispute={shouldFetch ? handleOpenDispute : undefined}
                onOpenChat={shouldFetch ? setActiveChatRequestId : undefined}
              />
            ))}
          </div>
        )}
      </main>

      {activeChatRequestId != null && (
        <BorrowingChatModal
          requestId={activeChatRequestId}
          onClose={() => setActiveChatRequestId(null)}
        />
      )}
    </>
  );
}
