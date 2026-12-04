import { describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import BorrowingRejectionForm from "../components/BorrowingRejectionForm";

function renderForm() {
  const onCancel = vi.fn();

  render(
    <BorrowingRejectionForm
      equipmentTitle="Arduino Starter Kit"
      onCancel={onCancel}
    />
  );

  return { onCancel };
}

describe("Borrowing Rejection Form", () => {
  it("displays the rejection heading", () => {
    renderForm();

    expect(
      screen.getByRole("heading", {
        name: "Reject borrowing request"
      })
    ).toBeInTheDocument();
  });

  it("identifies the equipment being rejected", () => {
    renderForm();

    expect(
      screen.getByText(
        "You are rejecting a request to borrow Arduino Starter Kit."
      )
    ).toBeInTheDocument();
  });

  it("keeps rejection submission disabled", () => {
    renderForm();

    fireEvent.click(
      screen.getByRole("button", {
        name: "Review Rejection"
      })
    );

    expect(
      screen.getByRole("button", {
        name: "Confirm Rejection"
      })
    ).toBeDisabled();
  });

  it("displays the submission availability message", () => {
    renderForm();

    fireEvent.click(
      screen.getByRole("button", {
        name: "Review Rejection"
      })
    );

    expect(screen.getByRole("status"))
      .toHaveTextContent(
        "Rejection submission is not yet available."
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