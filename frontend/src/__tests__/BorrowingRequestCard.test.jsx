import { describe, expect, it } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import BorrowingRequestCard from "../components/BorrowingRequestCard";

const request = {
  requestId: 1,
  equipmentId: 10,
  equipmentTitle: "Arduino Starter Kit",
  borrowerName: "Example Student",
  requestedDurationDays: 7,
  approvedDurationDays: null,
  status: "Pending",
  requestedAt: "2026-12-01T12:00:00Z"
};

function renderCard(props = {}) {
  return render(
    <MemoryRouter>
      <BorrowingRequestCard
        request={request}
        {...props}
      />
    </MemoryRouter>
  );
}

describe("Borrowing Request Card", () => {
  it("displays borrower information for incoming requests", () => {
    renderCard({ direction: "incoming" });

    expect(screen.getByText("Borrower"))
      .toBeInTheDocument();

    expect(screen.getByText("Example Student"))
      .toBeInTheDocument();
  });

  it("hides borrower information for outgoing requests", () => {
    renderCard({ direction: "outgoing" });

    expect(screen.queryByText("Borrower"))
      .not.toBeInTheDocument();

    expect(screen.queryByText("Example Student"))
      .not.toBeInTheDocument();
  });

  it("defaults to the outgoing card variant", () => {
    renderCard();

    expect(screen.queryByText("Borrower"))
      .not.toBeInTheDocument();

    expect(screen.getByText("Arduino Starter Kit"))
      .toBeInTheDocument();
  });

  it.each([
    undefined,
    "   "
  ])("handles unavailable borrower names: %s", (borrowerName) => {
    renderCard({
      direction: "incoming",
      request: {
        ...request,
        borrowerName
      }
    });

    const label = screen.getByText("Borrower");

    expect(label.parentElement)
      .toHaveTextContent("Not available");
  });
});

describe("Borrowing Approval Eligibility", () => {
  it("shows approval for pending incoming requests", () => {
    renderCard({ direction: "incoming" });

    expect(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    ).toBeInTheDocument();
  });

  it("hides approval for outgoing requests", () => {
    renderCard({ direction: "outgoing" });

    expect(
      screen.queryByRole("button", {
        name: "Approve Request"
      })
    ).not.toBeInTheDocument();
  });

  it.each([
    "Approved",
    "Rejected",
    "Cancelled",
    "HandedOver",
    "Returned",
    "Unknown"
  ])("hides approval for %s requests", status => {
    renderCard({
      direction: "incoming",
      request: {
        ...request,
        status
      }
    });

    expect(
      screen.queryByRole("button", {
        name: "Approve Request"
      })
    ).not.toBeInTheDocument();
  });

  it("opens the approval form with the requested duration", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    );

    expect(
      screen.getByLabelText(/approved duration/i)
    ).toHaveValue(7);
  });

  it("closes the approval form when cancelled", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Cancel"
      })
    );

    expect(
      screen.queryByLabelText(/approved duration/i)
    ).not.toBeInTheDocument();

    expect(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    ).toBeInTheDocument();
  });

  it("resets the duration when reopening the approval form", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    );

    fireEvent.change(
      screen.getByLabelText(/approved duration/i),
      { target: { value: "10" } }
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Cancel"
      })
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    );

    expect(
      screen.getByLabelText(/approved duration/i)
    ).toHaveValue(7);
  });
});

describe("Borrowing Rejection Eligibility", () => {
  it("shows rejection for pending incoming requests", () => {
    renderCard({ direction: "incoming" });

    expect(
      screen.getByRole("button", {
        name: "Reject Request"
      })
    ).toBeInTheDocument();
  });

  it("hides rejection for outgoing requests", () => {
    renderCard({ direction: "outgoing" });

    expect(
      screen.queryByRole("button", {
        name: "Reject Request"
      })
    ).not.toBeInTheDocument();
  });

  it.each([
    "Approved",
    "Rejected",
    "Cancelled",
    "HandedOver",
    "Returned",
    "Unknown"
  ])("hides rejection for %s requests", status => {
    renderCard({
      direction: "incoming",
      request: {
        ...request,
        status
      }
    });

    expect(
      screen.queryByRole("button", {
        name: "Reject Request"
      })
    ).not.toBeInTheDocument();
  });

  it("opens the rejection interface", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Reject Request"
      })
    );

    expect(
      screen.getByRole("heading", {
        name: "Reject borrowing request"
      })
    ).toBeInTheDocument();
  });

  it("restores both actions when rejection is cancelled", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Reject Request"
      })
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Cancel"
      })
    );

    expect(
      screen.queryByRole("heading", {
        name: "Reject borrowing request"
      })
    ).not.toBeInTheDocument();

    expect(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    ).toBeInTheDocument();

    expect(
      screen.getByRole("button", {
        name: "Reject Request"
      })
    ).toBeInTheDocument();
  });

  it("hides approval controls while rejecting", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Reject Request"
      })
    );

    expect(
      screen.queryByRole("button", {
        name: "Approve Request"
      })
    ).not.toBeInTheDocument();

    expect(
      screen.queryByLabelText(/approved duration/i)
    ).not.toBeInTheDocument();
  });

  it("hides rejection controls while approving", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    );

    expect(
      screen.queryByRole("button", {
        name: "Reject Request"
      })
    ).not.toBeInTheDocument();

    expect(
      screen.queryByRole("heading", {
        name: "Reject borrowing request"
      })
    ).not.toBeInTheDocument();
  });

  it("preserves pending status when rejection is cancelled", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Reject Request"
      })
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Cancel"
      })
    );

    expect(
      screen.getByText("Pending", { exact: true })
    ).toBeInTheDocument();
  });
});

describe("Borrowing Decision Workflow", () => {
  it("opens approval confirmation with the selected duration", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    );

    fireEvent.change(
      screen.getByRole("spinbutton"),
      { target: { value: "10" } }
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Review Approval"
      })
    );

    expect(
      screen.getByRole("heading", {
        name: "Confirm approval"
      })
    ).toBeInTheDocument();

    expect(screen.getByText("10 days"))
      .toBeInTheDocument();

    expect(
      screen.getByRole("button", {
        name: "Confirm Approval"
      })
    ).toBeDisabled();
  });

  it("preserves the selected duration when going back", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Approve Request"
      })
    );

    fireEvent.change(
      screen.getByRole("spinbutton"),
      { target: { value: "10" } }
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Review Approval"
      })
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Go Back"
      })
    );

    expect(screen.getByRole("spinbutton"))
      .toHaveValue(10);
  });

  it.each(["", "0", "-5", "1.5", "2147483648"])(
    "prevents reviewing invalid duration %s",
    duration => {
      renderCard({ direction: "incoming" });

      fireEvent.click(
        screen.getByRole("button", {
          name: "Approve Request"
        })
      );

      fireEvent.change(
        screen.getByRole("spinbutton"),
        { target: { value: duration } }
      );

      expect(
        screen.getByRole("button", {
          name: "Review Approval"
        })
      ).toBeDisabled();

      expect(
        screen.queryByRole("heading", {
          name: "Confirm approval"
        })
      ).not.toBeInTheDocument();
    }
  );

  it("opens rejection confirmation", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Reject Request"
      })
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Review Rejection"
      })
    );

    expect(
      screen.getByRole("heading", {
        name: "Confirm rejection"
      })
    ).toBeInTheDocument();

    expect(
      screen.getByRole("button", {
        name: "Confirm Rejection"
      })
    ).toBeDisabled();
  });

  it("returns to the rejection interface when going back", () => {
    renderCard({ direction: "incoming" });

    fireEvent.click(
      screen.getByRole("button", {
        name: "Reject Request"
      })
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Review Rejection"
      })
    );

    fireEvent.click(
      screen.getByRole("button", {
        name: "Go Back"
      })
    );

    expect(
      screen.getByRole("heading", {
        name: "Reject borrowing request"
      })
    ).toBeInTheDocument();
  });

  it.each(["Approval", "Rejection"])(
    "preserves pending status during %s confirmation",
    action => {
      renderCard({ direction: "incoming" });

      fireEvent.click(
        screen.getByRole("button", {
          name: action === "Approval"
            ? "Approve Request"
            : "Reject Request"
        })
      );

      fireEvent.click(
        screen.getByRole("button", {
          name: `Review ${action}`
        })
      );

      expect(
        screen.getByText("Pending", { exact: true })
      ).toBeInTheDocument();
    }
  );
});
