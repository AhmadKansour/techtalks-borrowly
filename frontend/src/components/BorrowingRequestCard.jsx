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
  onConfirmHandover,
  onConfirmReturn,
  onOpenDispute,
  onOpenChat,
}) {
  const isIncoming = direction === "incoming";
  const canDecide = isIncoming && request.status === "Pending";
  const canCancel =
    !isIncoming &&
    typeof onCancelRequest === "function" &&
    (request.status === "Pending" || request.status === "Approved");

  const hasCurrentPartyConfirmedHandover = isIncoming
    ? Boolean(request.ownerHandoverConfirmedAt)
    : Boolean(request.borrowerHandoverConfirmedAt);
  const canConfirmHandover =
    request.status === "Approved" &&
    typeof onConfirmHandover === "function";

  const hasOpenDispute = request.disputeStatus === "Open";
  const hasResolvedDispute = request.disputeStatus === "Resolved";
  const hasCurrentPartyConfirmedReturn = isIncoming
    ? Boolean(request.ownerReturnConfirmedAt)
    : Boolean(request.borrowerReturnConfirmedAt);
  const canConfirmReturn =
    request.status === "HandedOver" &&
    typeof onConfirmReturn === "function" &&
    !hasOpenDispute;
  const canOpenDispute =
    request.status === "HandedOver" &&
    typeof onOpenDispute === "function" &&
    !hasOpenDispute &&
    !hasResolvedDispute;

  const [decision, setDecision] = useState(null);
  const [cancelling, setCancelling] = useState(false);
  const [confirmingHandover, setConfirmingHandover] = useState(false);
  const [confirmingReturn, setConfirmingReturn] = useState(false);
  const [disputeOpen, setDisputeOpen] = useState(false);
  const [disputeReason, setDisputeReason] = useState("");
  const [submittingDispute, setSubmittingDispute] = useState(false);

  async function handleCancelClick() {
    if (!canCancel || cancelling) return;
    setCancelling(true);
    try {
      await onCancelRequest(request.requestId);
    } finally {
      setCancelling(false);
    }
  }

  async function handleConfirmHandoverClick() {
    if (!canConfirmHandover || hasCurrentPartyConfirmedHandover || confirmingHandover) return;
    setConfirmingHandover(true);
    try {
      await onConfirmHandover(request.requestId);
    } finally {
      setConfirmingHandover(false);
    }
  }

  async function handleConfirmReturnClick() {
    if (!canConfirmReturn || hasCurrentPartyConfirmedReturn || confirmingReturn) return;
    setConfirmingReturn(true);
    try {
      await onConfirmReturn(request.requestId);
    } finally {
      setConfirmingReturn(false);
    }
  }

  async function handleDisputeSubmit(e) {
    e.preventDefault();
    if (!disputeReason.trim() || submittingDispute) return;
    setSubmittingDispute(true);
    try {
      const result = await onOpenDispute(request.requestId, disputeReason.trim());
      if (result === false) return;
      setDisputeOpen(false);
      setDisputeReason("");
    } finally {
      setSubmittingDispute(false);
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

      <div className="borrowing-decision-actions">
        <Link
          to={`/equipment/${request.equipmentId}`}
          className="equipment-secondary-button borrowing-card-link"
        >
          View Equipment
        </Link>

        {typeof onOpenChat === "function" && (
          <button
            type="button"
            className="equipment-secondary-button"
            onClick={() => onOpenChat(request.requestId)}
          >
            Open Chat
          </button>
        )}
      </div>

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

      {canConfirmHandover && (
        <div className="borrowing-lifecycle-box">
          <p className="borrowing-lifecycle-meta">
            Handover confirmation:{" "}
            Borrower {request.borrowerHandoverConfirmedAt ? "Confirmed" : "Pending"} ·{" "}
            Owner {request.ownerHandoverConfirmedAt ? "Confirmed" : "Pending"}
          </p>
          <div className="borrowing-decision-actions">
            <button
              type="button"
              className="equipment-primary-button"
              disabled={hasCurrentPartyConfirmedHandover || confirmingHandover}
              onClick={handleConfirmHandoverClick}
            >
              {hasCurrentPartyConfirmedHandover
                ? "Handover Confirmed (Waiting for other party)"
                : confirmingHandover
                  ? "Confirming..."
                  : "Confirm Handover"}
            </button>
          </div>
        </div>
      )}

      {request.status === "HandedOver" && (canConfirmReturn || hasOpenDispute || hasResolvedDispute || canOpenDispute) && (
        <div className="borrowing-lifecycle-box">
          <p className="borrowing-lifecycle-meta">
            Return confirmation:{" "}
            Borrower {request.borrowerReturnConfirmedAt ? "Confirmed" : "Pending"} ·{" "}
            Owner {request.ownerReturnConfirmedAt ? "Confirmed" : "Pending"}
          </p>

          {hasOpenDispute && (
            <div role="status" className="borrowing-dispute-banner open">
              <strong>Dispute Open:</strong> {request.disputeReason}
              <p>Return confirmation is paused until an administrator resolves this dispute.</p>
            </div>
          )}

          {hasResolvedDispute && (
            <div role="status" className="borrowing-dispute-banner resolved">
              <strong>Dispute Resolved:</strong> {request.resolutionNote}
            </div>
          )}

          <div className="borrowing-decision-actions">
            {canConfirmReturn && (
              <button
                type="button"
                className="equipment-primary-button"
                disabled={hasCurrentPartyConfirmedReturn || confirmingReturn}
                onClick={handleConfirmReturnClick}
              >
                {hasCurrentPartyConfirmedReturn
                  ? "Return Confirmed (Waiting for other party)"
                  : confirmingReturn
                    ? "Confirming..."
                    : "Confirm Return"}
              </button>
            )}

            {canOpenDispute && !disputeOpen && (
              <button
                type="button"
                className="borrowing-danger-button"
                onClick={() => setDisputeOpen(true)}
              >
                Report Dispute
              </button>
            )}
          </div>

          {canOpenDispute && disputeOpen && (
            <form onSubmit={handleDisputeSubmit} className="borrowing-dispute-form">
              <label htmlFor={`dispute-reason-${request.requestId}`}>
                Describe the issue
              </label>
              <textarea
                id={`dispute-reason-${request.requestId}`}
                rows={3}
                maxLength={500}
                required
                placeholder="Explain the return issue or equipment condition..."
                value={disputeReason}
                onChange={(e) => setDisputeReason(e.target.value)}
              />
              <div className="borrowing-decision-actions">
                <button
                  type="submit"
                  className="borrowing-danger-button"
                  disabled={submittingDispute || !disputeReason.trim()}
                >
                  {submittingDispute ? "Submitting..." : "Submit Dispute"}
                </button>
                <button
                  type="button"
                  className="equipment-secondary-button"
                  disabled={submittingDispute}
                  onClick={() => {
                    setDisputeOpen(false);
                    setDisputeReason("");
                  }}
                >
                  Cancel
                </button>
              </div>
            </form>
          )}
        </div>
      )}

      {request.status === "Returned" && hasResolvedDispute && (
        <div className="borrowing-dispute-banner resolved">
          <strong>Dispute Resolved:</strong> {request.resolutionNote}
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
