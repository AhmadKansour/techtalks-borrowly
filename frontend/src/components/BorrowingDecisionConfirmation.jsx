import { useState } from "react";
import { extractApiError } from "../services/api";

export default function BorrowingDecisionConfirmation({
  decision,
  equipmentTitle,
  approvedDurationDays,
  onBack,
  onConfirm,
}) {
  const isApproval = decision === "approve";
  const isLive = typeof onConfirm === "function";
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState("");

  async function handleConfirm() {
    if (!isLive || submitting) return;

    setError("");
    setSubmitting(true);
    try {
      await onConfirm();
    } catch (err) {
      setError(
        extractApiError(
          err,
          `Unable to ${isApproval ? "approve" : "reject"} borrowing request.`
        ).message
      );
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <section className="borrowing-request-form">
      <h3>
        {isApproval ? "Confirm approval" : "Confirm rejection"}
      </h3>

      <p>
        Review your decision before submitting it.
      </p>

      <dl className="borrowing-card-details">
        <div>
          <dt>Equipment</dt>
          <dd>{equipmentTitle}</dd>
        </div>

        <div>
          <dt>Decision</dt>
          <dd>{isApproval ? "Approve" : "Reject"}</dd>
        </div>

        {isApproval && (
          <div>
            <dt>Approved duration</dt>
            <dd>
              {approvedDurationDays}{" "}
              {approvedDurationDays === 1 ? "day" : "days"}
            </dd>
          </div>
        )}
      </dl>

      <p>
        {isApproval
          ? "You are allowing the borrower to borrow this equipment for the approved duration."
          : "You are declining this borrowing request."}
      </p>

      {error && (
        <p className="borrowing-validation-error" role="alert">
          {error}
        </p>
      )}

      <div className="equipment-form">
        <button
          type="button"
          className={
            isApproval
              ? "equipment-primary-button"
              : "borrowing-danger-button"
          }
          disabled={!isLive || submitting}
          onClick={handleConfirm}
        >
          {submitting
            ? "Submitting..."
            : isApproval
            ? "Confirm Approval"
            : "Confirm Rejection"}
        </button>

        {!isLive && (
          <p role="status">
            {isApproval ? "Approval" : "Rejection"} submission is not yet available.
          </p>
        )}

        <button
          type="button"
          className="equipment-secondary-button"
          onClick={onBack}
          disabled={submitting}
        >
          Go Back
        </button>
      </div>
    </section>
  );
}
