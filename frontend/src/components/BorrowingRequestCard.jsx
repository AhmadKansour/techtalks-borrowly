import { useState } from "react";
import { Link } from "react-router-dom";
import BorrowingStatus from "./BorrowingStatus";
import BorrowingApprovalForm from "./BorrowingApprovalForm";
import BorrowingRejectionForm from "./BorrowingRejectionForm";

function formatDuration(days) {
  if (days == null) return "Not specified";

  return `${days} ${days === 1 ? "day" : "days"}`;
}

function formatDate(value) {
  if (!value) return "Not available";

  const date = new Date(value);

  if (Number.isNaN(date.getTime())) {
    return "Not available";
  }

  return date.toLocaleDateString();
}

export default function BorrowingRequestCard({
  request,
  direction = "outgoing",
  onApprove,
  onReject,
  onCancelRequest,
}) {
  const isIncoming = direction === "incoming";
  const canDecide = isIncoming && request.status === "Pending";
  const canCancel =
    !isIncoming &&
    typeof onCancelRequest === "function" &&
    (request.status === "Pending" || request.status === "Approved");

  const [decision, setDecision] = useState(null);
  const [cancelling, setCancelling] = useState(false);

  async function handleCancelClick() {
    if (!canCancel || cancelling) return;
    setCancelling(true);
    try {
      await onCancelRequest(request.requestId);
    } finally {
      setCancelling(false);
    }
  }

  return (
    <article className="borrowing-request-card">
      <div className="borrowing-card-header">
        <h2>{request.equipmentTitle}</h2>

        <BorrowingStatus status={request.status} />
      </div>

      <dl className="borrowing-card-details">
        {isIncoming && (
          <div>
            <dt>Borrower</dt>
            <dd>
              {request.borrowerName?.trim() || "Not available"}
            </dd>
          </div>
        )}
        <div>
          <dt>Requested duration</dt>
          <dd>{formatDuration(request.requestedDurationDays)}</dd>
        </div>

        <div>
          <dt>Approved duration</dt>
          <dd>
            {request.approvedDurationDays == null
              ? "Not approved yet"
              : formatDuration(request.approvedDurationDays)}
          </dd>
        </div>

        <div>
          <dt>Requested on</dt>
          <dd>{formatDate(request.requestedAt)}</dd>
        </div>
      </dl>

      <Link
        to={`/equipment/${request.equipmentId}`}
        className="equipment-secondary-button borrowing-card-link"
      >
        View Equipment
      </Link>

      {canCancel && (
        <div className="borrowing-decision-actions">
          <button
            type="button"
            className="borrowing-danger-button"
            disabled={cancelling}
            onClick={handleCancelClick}
          >
            {cancelling ? "Cancelling..." : "Cancel Request"}
          </button>
        </div>
      )}

      {canDecide && (
        decision === "approve" ? (
          <BorrowingApprovalForm
            key={request.requestId}
            equipmentTitle={request.equipmentTitle}
            requestedDurationDays={request.requestedDurationDays}
            onCancel={() => setDecision(null)}
            onConfirm={
              onApprove
                ? async (days) => {
                    await onApprove(request.requestId, days);
                    setDecision(null);
                  }
                : undefined
            }
          />
        ) : decision === "reject" ? (
          <BorrowingRejectionForm
            equipmentTitle={request.equipmentTitle}
            onCancel={() => setDecision(null)}
            onConfirm={
              onReject
                ? async () => {
                    await onReject(request.requestId);
                    setDecision(null);
                  }
                : undefined
            }
          />
        ) : (
          <div className="borrowing-decision-actions">
            <button
              type="button"
              className="equipment-primary-button"
              onClick={() => setDecision("approve")}
            >
              Approve Request
            </button>

            <button
              type="button"
              className="borrowing-danger-button"
              onClick={() => setDecision("reject")}
            >
              Reject Request
            </button>
          </div>
        )
      )}
    </article>
  );
}
