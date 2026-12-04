import { useState } from "react";
import { createBorrowingRequest } from "../services/borrowing";
import { extractApiError } from "../services/api";
import { MAX_DURATION, validateDuration } from "../utils/borrowingValidation";

export default function BorrowingRequestForm({
  equipmentId,
  equipmentTitle,
  onCancel,
  onSuccess,
}) {
  const [duration, setDuration] = useState("");
  const [touched, setTouched] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState("");

  const isLive = equipmentId != null;
  const validationError = validateDuration(duration);
  const showError = touched && Boolean(validationError);

  async function handleSubmit(event) {
    event.preventDefault();
    setTouched(true);
    setSubmitError("");

    if (!isLive || validationError) return;

    setSubmitting(true);
    try {
      const created = await createBorrowingRequest({
        equipmentId: Number(equipmentId),
        durationDays: Number(duration),
      });
      onSuccess?.(created);
    } catch (err) {
      setSubmitError(
        extractApiError(err, "Unable to submit borrowing request.").message
      );
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <section className="borrowing-request-form">
      <h2>Request Equipment</h2>

      <p>
        You are requesting to borrow {equipmentTitle}.
      </p>

      <form
        className="equipment-form"
        onSubmit={handleSubmit}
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
            setSubmitError("");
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

        {submitError && (
          <p className="borrowing-validation-error" role="alert">
            {submitError}
          </p>
        )}

        <p>
          The equipment owner will review your request
          and decide whether to approve it.
        </p>

        <button
          type="submit"
          className="equipment-primary-button"
          disabled={!isLive || Boolean(validationError) || submitting}
        >
          {submitting ? "Submitting..." : "Submit Request"}
        </button>

        {!isLive && (
          <p role="status">
            Request submission is not yet available.
          </p>
        )}

        <button
          type="button"
          className="equipment-secondary-button"
          onClick={onCancel}
          disabled={submitting}
        >
          Cancel
        </button>
      </form>
    </section>
  );
}
