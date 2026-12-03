export default function BorrowingRejectionForm({
  equipmentTitle,
  onCancel
}) {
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
          disabled
        >
          Confirm Rejection
        </button>

        <p role="status">
          Rejection submission is not yet available.
        </p>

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