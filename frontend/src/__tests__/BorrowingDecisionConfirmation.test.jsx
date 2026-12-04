import { describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import BorrowingDecisionConfirmation from "../components/BorrowingDecisionConfirmation";

function renderConfirmation(props = {}) {
  const onBack = vi.fn();

  render(
    <BorrowingDecisionConfirmation
      decision="approve"
      equipmentTitle="Arduino Starter Kit"
      approvedDurationDays={7}
      onBack={onBack}
      {...props}
    />
  );

  return { onBack };
}

describe("Borrowing Decision Confirmation", () => {
  it("displays the approval confirmation heading", () => {
    renderConfirmation();

    expect(
      screen.getByRole("heading", {
        name: "Confirm approval"
      })
    ).toBeInTheDocument();
  });

  it("displays the equipment title", () => {
    renderConfirmation();

    expect(
      screen.getByText("Arduino Starter Kit")
    ).toBeInTheDocument();
  });

  it("displays the selected approval decision", () => {
    renderConfirmation();

    expect(
      screen.getByText("Approve", { exact: true })
    ).toBeInTheDocument();
  });

  it("displays the approved duration", () => {
    renderConfirmation();

    expect(screen.getByText("7 days"))
      .toBeInTheDocument();
  });

  it("uses singular wording for one day", () => {
    renderConfirmation({
      approvedDurationDays: 1
    });

    expect(screen.getByText("1 day"))
      .toBeInTheDocument();
  });

  it("disables final approval submission", () => {
    renderConfirmation();

    expect(
      screen.getByRole("button", {
        name: "Confirm Approval"
      })
    ).toBeDisabled();
  });

  it("displays the approval availability message", () => {
    renderConfirmation();

    expect(screen.getByRole("status"))
      .toHaveTextContent(
        "Approval submission is not yet available."
      );
  });

  it("displays the rejection confirmation heading", () => {
    renderConfirmation({ decision: "reject" });

    expect(
      screen.getByRole("heading", {
        name: "Confirm rejection"
      })
    ).toBeInTheDocument();
  });

  it("displays the selected rejection decision", () => {
    renderConfirmation({ decision: "reject" });

    expect(
      screen.getByText("Reject", { exact: true })
    ).toBeInTheDocument();
  });

  it("does not display an approved duration for rejection", () => {
    renderConfirmation({ decision: "reject" });

    expect(
      screen.queryByText("Approved duration", {
        exact: true
      })
    ).not.toBeInTheDocument();
  });

  it("disables final rejection submission", () => {
    renderConfirmation({ decision: "reject" });

    expect(
      screen.getByRole("button", {
        name: "Confirm Rejection"
      })
    ).toBeDisabled();
  });

  it("displays the rejection availability message", () => {
    renderConfirmation({ decision: "reject" });

    expect(screen.getByRole("status"))
      .toHaveTextContent(
        "Rejection submission is not yet available."
      );
  });

  it.each(["approve", "reject"])(
    "calls the back callback for %s",
    decision => {
      const { onBack } = renderConfirmation({
        decision
      });

      fireEvent.click(
        screen.getByRole("button", {
          name: "Go Back"
        })
      );

      expect(onBack).toHaveBeenCalledTimes(1);
    }
  );
});