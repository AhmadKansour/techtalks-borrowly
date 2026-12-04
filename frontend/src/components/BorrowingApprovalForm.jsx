import { useId, useState } from "react";
import BorrowingDecisionConfirmation from "./BorrowingDecisionConfirmation";
import {
  MAX_DURATION,
  validateDuration
} from "../utils/borrowingValidation";

export default function BorrowingApprovalForm({
  equipmentTitle,
  requestedDurationDays,
  onCancel,
  onConfirm,
}) {
  const inputId = useId();
  const errorId = `${inputId}-error`;

  const [duration, setDuration] = useState(
    String(requestedDurationDays ?? "")
  );

  const [touched, setTouched] = useState(false);
  const [reviewing, setReviewing] = useState(false);

  const validationError = validateDuration(duration);
  const showError = touched && Boolean(validationError);

  function handleSubmit(event) {
    event.preventDefault();
    setTouched(true);

    if (validationError) return;

    setReviewing(true);
  }

  if (reviewing) {
    return (
      <BorrowingDecisionConfirmation
        decision="approve"
        equipmentTitle={equipmentTitle}
        approvedDurationDays={Number(duration)}
        onBack={() => setReviewing(false)}
        onConfirm={onConfirm ? () => onConfirm(Number(duration)) : undefined}
      />
    );
  }

  return (
    <section className="borrowing-request-form">
      <h3>Approve borrowing request</h3>

      <form
        className="equipment-form"
        onSubmit={handleSubmit}
      >
        <label htmlFor={inputId}>
          Approved duration (days)
        </label>

        <input
          id={inputId}
          type="number"
          min="1"
          max={MAX_DURATION}
          step="1"
          value={duration}
          onChange={event => {
            setDuration(event.target.value);
            setTouched(true);
          }}
          onBlur={() => setTouched(true)}
          aria-invalid={showError}
          aria-describedby={
            showError ? errorId : undefined
          }
          required
        />

        {showError && (
          <p
            id={errorId}
            className="borrowing-validation-error"
            role="alert"
          >
            {validationError}
          </p>
        )}

        <p>
          Specify how many days the borrower may
          keep your equipment.
        </p>

        <button
          type="submit"
          className="equipment-primary-button"
          disabled={Boolean(validationError)}
        >
          Review Approval
        </button>

        <button
          type="button"
          className="equipment-secondary-button"
          onClick={onCancel}
        >
          Cancel
        </button>
      </form>
    </section>
  );
}