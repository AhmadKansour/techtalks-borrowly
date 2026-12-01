import { describe, expect, it } from "vitest";
import { render, screen } from "@testing-library/react";
import BorrowingStatus from "../components/BorrowingStatus";

describe("Borrowing Status Indicators", () => {
  it.each([
    ["Pending", "Pending", "pending"],
    ["Approved", "Approved", "approved"],
    ["Rejected", "Rejected", "rejected"],
    ["Cancelled", "Cancelled", "cancelled"],
    ["HandedOver", "Handed Over", "handed-over"],
    ["Returned", "Returned", "returned"]
  ])("renders %s correctly", (status, label, className) => {
    render(<BorrowingStatus status={status} />);

    expect(screen.getByText(label))
      .toHaveClass("borrowing-status", className);
  });

  it.each([
    undefined,
    null,
    "",
    "UnexpectedStatus"
  ])("handles unknown status %s safely", status => {
    render(<BorrowingStatus status={status} />);

    expect(screen.getByText("Unknown"))
      .toHaveClass("borrowing-status", "unknown");
  });
});