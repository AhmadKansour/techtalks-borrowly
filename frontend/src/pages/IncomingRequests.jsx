import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import BorrowingChatModal from "../components/BorrowingChatModal";
import BorrowingRequestCard from "../components/BorrowingRequestCard";
import { extractApiError } from "../services/api";
import {
  approveBorrowingRequest,
  confirmHandover,
  confirmReturn,
  getIncomingBorrowingRequests,
  openBorrowingDispute,
  rejectBorrowingRequest,
} from "../services/borrowing";

export default function IncomingRequests({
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
    getIncomingBorrowingRequests()
      .then((data) => {
        if (active) setFetchedRequests(Array.isArray(data) ? data : []);
      })
      .catch((err) => {
        if (active) {
          setFetchError(extractApiError(err, "Unable to retrieve incoming requests.").message);
        }
      })
      .finally(() => {
        if (active) setFetchLoading(false);
      });

    return () => {
      active = false;
    };
  }, [shouldFetch]);

  async function handleApprove(requestId, approvedDurationDays) {
    const updated = await approveBorrowingRequest(requestId, approvedDurationDays);
    setFetchedRequests((prev) =>
      prev.map((item) => (item.requestId === requestId ? updated : item))
    );
  }

  async function handleReject(requestId) {
    const updated = await rejectBorrowingRequest(requestId);
    setFetchedRequests((prev) =>
      prev.map((item) => (item.requestId === requestId ? updated : item))
    );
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

        {actionError && (
          <p role="alert" className="equipment-error">
            {actionError}
          </p>
        )}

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
                onApprove={shouldFetch ? handleApprove : undefined}
                onReject={shouldFetch ? handleReject : undefined}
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
