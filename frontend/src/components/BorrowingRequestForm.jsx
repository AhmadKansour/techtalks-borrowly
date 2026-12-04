import { useState } from "react";

import { MAX_DURATION, validateDuration } from "../utils/borrowingValidation";

export default function BorrowingRequestForm({
  equipmentTitle,
  onCancel
}) {
  const [duration, setDuration] = useState("");
  const [touched, setTouched] = useState(false);

  const validationError = validateDuration(duration);
  const showError = touched && Boolean(validationError);

  return (
    <section className="borrowing-request-form">
      <h2>Request Equipment</h2>

      <p>
        You are requesting to borrow {equipmentTitle}.
      </p>

      <form
        className="equipment-form"
        onSubmit={event => event.preventDefault()}
      >
        <label htmlFor="borrowing-duration">
          Requested duration (days)
        </label>

        <input
          id="borrowing-duration"
          type="number"
          min="1"
          max={MAX_DURATION}
          step="1"
          placeholder="Enter number of days"
          value={duration}
          onChange={event => {
            setDuration(event.target.value);
            setTouched(true);
          }}
          onBlur={() => setTouched(true)}
          aria-invalid={showError}
          aria-describedby={
            showError ? "borrowing-duration-error" : undefined
          }
          required
        />

        {showError && (
          <p
            id="borrowing-duration-error"
            className="borrowing-validation-error"
            role="alert"
          >
            {validationError}
          </p>
        )}

        <p>
          The equipment owner will review your request
          and decide whether to approve it.
        </p>

        <button
          type="submit"
          className="equipment-primary-button"
          disabled
        >
          Submit Request
        </button>

        <p role="status">
          Request submission is not yet available.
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