export default function BorrowingDecisionConfirmation({
  decision,
  equipmentTitle,
  approvedDurationDays,
  onBack
}) {
  const isApproval = decision === "approve";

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

      <div className="equipment-form">
        <button
          type="button"
          className={
            isApproval
              ? "equipment-primary-button"
              : "borrowing-danger-button"
          }
          disabled
        >
          {isApproval ? "Confirm Approval" : "Confirm Rejection"}
        </button>

        <p role="status">
          {isApproval ? "Approval" : "Rejection"} submission is not yet available.
        </p>

        <button
          type="button"
          className="equipment-secondary-button"
          onClick={onBack}
        >
          Go Back
        </button>
      </div>
    </section>
  );
}