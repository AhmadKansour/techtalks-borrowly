import { useState } from "react";
import BorrowingDecisionConfirmation from "./BorrowingDecisionConfirmation";

export default function BorrowingRejectionForm({
  equipmentTitle,
  onCancel,
  onConfirm,
}) {
  const [reviewing, setReviewing] = useState(false);

  if (reviewing) {
    return (
      <BorrowingDecisionConfirmation
        decision="reject"
        equipmentTitle={equipmentTitle}
        onBack={() => setReviewing(false)}
        onConfirm={onConfirm}
      />
    );
  }

  return (
    <section className="borrowing-request-form">
      <h3>Reject borrowing request</h3>

      <p>
        You are rejecting a request to borrow {equipmentTitle}.
      </p>

      <div className="equipment-form">
        <button
          type="button"
          className="borrowing-danger-button"
          onClick={() => setReviewing(true)}
        >
          Review Rejection
        </button>

        <button
          type="button"
          className="equipment-secondary-button"
          onClick={onCancel}
        >
          Cancel
        </button>
      </div>
    </section>
  );
}