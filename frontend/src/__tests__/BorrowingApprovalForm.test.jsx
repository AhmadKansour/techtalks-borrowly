import { describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import BorrowingApprovalForm from "../components/BorrowingApprovalForm";

function renderForm(requestedDurationDays = 7) {
  const onCancel = vi.fn();

  render(
    <BorrowingApprovalForm
      requestedDurationDays={requestedDurationDays}
      onCancel={onCancel}
    />
  );

  return {
    onCancel,
    input: screen.getByLabelText(/approved duration/i)
  };
}

describe("Borrowing Approval Form", () => {
  it("prefills the requested borrowing duration", () => {
    const { input } = renderForm();

    expect(input).toHaveValue(7);
  });

  it("does not display validation errors initially", () => {
    renderForm();

    expect(screen.queryByRole("alert"))
      .not.toBeInTheDocument();
  });

  it("validates an empty duration", () => {
    const { input } = renderForm();

    fireEvent.change(input, {
      target: { value: "" }
    });

    expect(screen.getByRole("alert"))
      .toHaveTextContent("Please enter a borrowing duration.");
  });

  it.each(["0", "-5", "1.5"])(
    "rejects invalid duration %s",
    value => {
      const { input } = renderForm();

      fireEvent.change(input, {
        target: { value }
      });

      expect(screen.getByRole("alert"))
        .toHaveTextContent(
          "Please enter a positive whole number of days."
        );

      expect(input)
        .toHaveAttribute("aria-invalid", "true");
    }
  );

  it.each(["1", "10", "2147483647"])(
    "accepts valid duration %s",
    value => {
      const { input } = renderForm();

      fireEvent.change(input, {
        target: { value }
      });

      expect(screen.queryByRole("alert"))
        .not.toBeInTheDocument();

      expect(input)
        .toHaveAttribute("aria-invalid", "false");
    }
  );

  it("rejects durations exceeding the C# integer limit", () => {
    const { input } = renderForm();

    fireEvent.change(input, {
      target: { value: "2147483648" }
    });

    expect(screen.getByRole("alert"))
      .toHaveTextContent(
        "The borrowing duration is too large."
      );
  });

  it("keeps approval submission disabled before API integration", () => {
    renderForm();

    fireEvent.click(
      screen.getByRole("button", {
        name: "Review Approval"
      })
    );

    expect(
      screen.getByRole("button", {
        name: "Confirm Approval"
      })
    ).toBeDisabled();

    expect(screen.getByRole("status"))
      .toHaveTextContent(
        "Approval submission is not yet available."
      );
  });

  it("calls the cancel callback", () => {
    const { onCancel } = renderForm();

    fireEvent.click(
      screen.getByRole("button", {
        name: "Cancel"
      })
    );

    expect(onCancel).toHaveBeenCalledTimes(1);
  });
});