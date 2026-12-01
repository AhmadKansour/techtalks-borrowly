const STATUS_CONFIG = {
  Pending: {
    label: "Pending",
    className: "pending"
  },
  Approved: {
    label: "Approved",
    className: "approved"
  },
  Rejected: {
    label: "Rejected",
    className: "rejected"
  },
  Cancelled: {
    label: "Cancelled",
    className: "cancelled"
  },
  HandedOver: {
    label: "Handed Over",
    className: "handed-over"
  },
  Returned: {
    label: "Returned",
    className: "returned"
  }
};

const UNKNOWN_STATUS = {
  label: "Unknown",
  className: "unknown"
};

export default function BorrowingStatus({ status }) {
  const config = Object.hasOwn(STATUS_CONFIG, status)
    ? STATUS_CONFIG[status]
    : UNKNOWN_STATUS;

  return (
    <span className={`borrowing-status ${config.className}`}>
      {config.label}
    </span>
  );
}