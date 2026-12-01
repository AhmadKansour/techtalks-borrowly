import { describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import BorrowingRequestForm from "../components/BorrowingRequestForm";

function renderForm() {
  const onCancel = vi.fn();

  render(
    <BorrowingRequestForm
      equipmentTitle="Arduino Starter Kit"
      onCancel={onCancel}
    />
  );

  return {
    onCancel,
    input: screen.getByLabelText(/requested duration/i)
  };
}

describe("Borrowing Request Form", () => {
  it("displays the selected equipment", () => {
    renderForm();

    expect(
      screen.getByText(/you are requesting to borrow Arduino Starter Kit/i)
    ).toBeInTheDocument();
  });

  it("does not show validation errors initially", () => {
    renderForm();

    expect(screen.queryByRole("alert"))
      .not.toBeInTheDocument();
  });

  it("validates an empty duration after blur", () => {
    const { input } = renderForm();

    fireEvent.blur(input);

    expect(screen.getByRole("alert"))
      .toHaveTextContent("Please enter a borrowing duration.");
  });

  it.each(["0", "-5", "1.5"])(
    "rejects invalid duration %s",
    value => {
      const { input } = renderForm();

      fireEvent.change(input, { target: { value } });

      expect(screen.getByRole("alert"))
        .toHaveTextContent("Please enter a positive whole number of days.");

      expect(input).toHaveAttribute("aria-invalid", "true");
    }
  );

  it.each(["1", "7", "2147483647"])(
    "accepts valid duration %s",
    value => {
      const { input } = renderForm();

      fireEvent.change(input, { target: { value } });

      expect(screen.queryByRole("alert"))
        .not.toBeInTheDocument();

      expect(input).toHaveAttribute("aria-invalid", "false");
    }
  );

  it("rejects durations exceeding the C# integer limit", () => {
    const { input } = renderForm();

    fireEvent.change(input, {
      target: { value: "2147483648" }
    });

    expect(screen.getByRole("alert"))
      .toHaveTextContent("The borrowing duration is too large.");
  });

  it("keeps submission disabled before API integration", () => {
    const { input } = renderForm();

    fireEvent.change(input, { target: { value: "7" } });

    expect(
      screen.getByRole("button", { name: "Submit Request" })
    ).toBeDisabled();
  });

  it("calls the cancel callback", () => {
    const { onCancel } = renderForm();

    fireEvent.click(
      screen.getByRole("button", { name: "Cancel" })
    );

    expect(onCancel).toHaveBeenCalledTimes(1);
  });
});