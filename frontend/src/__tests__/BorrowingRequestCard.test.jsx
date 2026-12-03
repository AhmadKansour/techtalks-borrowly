import { describe, expect, it } from "vitest";
import { render, screen } from "@testing-library/react";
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