import { useState } from "react";

export default function BorrowingRequestForm({
  equipmentTitle,
  onCancel
}) {
  const [duration, setDuration] = useState("");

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
          step="1"
          placeholder="Enter number of days"
          value={duration}
          onChange={event => setDuration(event.target.value)}
          required
        />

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