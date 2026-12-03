import { useId, useState } from "react";
import {
  MAX_DURATION,
  validateDuration
} from "../utils/borrowingValidation";

export default function BorrowingApprovalForm({
  requestedDurationDays,
  onCancel
}) {
  const inputId = useId();
  const errorId = `${inputId}-error`;

  const [duration, setDuration] = useState(
    String(requestedDurationDays ?? "")
  );

  const [touched, setTouched] = useState(false);

  const validationError = validateDuration(duration);
  const showError = touched && Boolean(validationError);

  return (
    <section className="borrowing-request-form">
      <h3>Approve borrowing request</h3>

      <form
        className="equipment-form"
        onSubmit={event => event.preventDefault()}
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
          disabled
        >
          Confirm Approval
        </button>

        <p role="status">
          Approval submission is not yet available.
        </p>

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