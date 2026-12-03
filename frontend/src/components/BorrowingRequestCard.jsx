import { useState } from "react";
import { Link } from "react-router-dom";
import BorrowingStatus from "./BorrowingStatus";
import BorrowingApprovalForm from "./BorrowingApprovalForm";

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
  direction = "outgoing"
}) {
  const isIncoming = direction === "incoming";
  const canDecide = isIncoming && request.status === "Pending";
  const [approvalOpen, setApprovalOpen] = useState(false);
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

      {canDecide && (
        approvalOpen ? (
          <BorrowingApprovalForm
            key={request.requestId}
            requestedDurationDays={request.requestedDurationDays}
            onCancel={() => setApprovalOpen(false)}
          />
        ) : (
          <button
            type="button"
            className="equipment-primary-button"
            onClick={() => setApprovalOpen(true)}
          >
            Approve Request
          </button>
        )
      )}
    </article>
  );
}