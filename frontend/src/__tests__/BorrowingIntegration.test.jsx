import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import BorrowingRequestForm from "../components/BorrowingRequestForm";
import IncomingRequests from "../pages/IncomingRequests";
import OutgoingRequests from "../pages/OutgoingRequests";
import * as borrowingService from "../services/borrowing";

vi.mock("../components/AppNavbar", () => ({
  default: () => <nav>Borrowly Navigation</nav>,
}));

vi.mock("../services/borrowing", () => ({
  createBorrowingRequest: vi.fn(),
  getOutgoingBorrowingRequests: vi.fn(),
  getIncomingBorrowingRequests: vi.fn(),
  approveBorrowingRequest: vi.fn(),
  rejectBorrowingRequest: vi.fn(),
  cancelBorrowingRequest: vi.fn(),
}));

describe("Borrowing API Integration", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("submits a borrowing request when equipmentId is provided and calls onSuccess", async () => {
    const onSuccess = vi.fn();
    borrowingService.createBorrowingRequest.mockResolvedValueOnce({
      requestId: 42,
      equipmentId: 10,
      status: "Pending",
    });

    render(
      <BorrowingRequestForm
        equipmentId={10}
        equipmentTitle="Arduino Starter Kit"
        onCancel={vi.fn()}
        onSuccess={onSuccess}
      />
    );

    fireEvent.change(screen.getByLabelText(/requested duration/i), {
      target: { value: "5" },
    });

    const submitBtn = screen.getByRole("button", { name: /submit request/i });
    expect(submitBtn).toBeEnabled();
    fireEvent.click(submitBtn);

    await waitFor(() => {
      expect(borrowingService.createBorrowingRequest).toHaveBeenCalledWith({
        equipmentId: 10,
        durationDays: 5,
      });
      expect(onSuccess).toHaveBeenCalled();
    });
  });

  it("displays API error when borrowing request submission fails", async () => {
    borrowingService.createBorrowingRequest.mockRejectedValueOnce({
      response: {
        status: 409,
        data: { message: "You already have a pending request for this equipment." },
      },
    });

    render(
      <BorrowingRequestForm
        equipmentId={10}
        equipmentTitle="Arduino Starter Kit"
        onCancel={vi.fn()}
      />
    );

    fireEvent.change(screen.getByLabelText(/requested duration/i), {
      target: { value: "5" },
    });
    fireEvent.click(screen.getByRole("button", { name: /submit request/i }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "You already have a pending request for this equipment."
    );
  });

  it("fetches outgoing requests and cancels a pending request", async () => {
    borrowingService.getOutgoingBorrowingRequests.mockResolvedValueOnce([
      {
        requestId: 1,
        equipmentId: 10,
        equipmentTitle: "Oscilloscope",
        requestedDurationDays: 4,
        approvedDurationDays: null,
        status: "Pending",
        requestedAt: "2026-12-01T12:00:00Z",
      },
    ]);
    borrowingService.cancelBorrowingRequest.mockResolvedValueOnce({
      requestId: 1,
      equipmentId: 10,
      equipmentTitle: "Oscilloscope",
      requestedDurationDays: 4,
      approvedDurationDays: null,
      status: "Cancelled",
      requestedAt: "2026-12-01T12:00:00Z",
    });

    render(
      <MemoryRouter>
        <OutgoingRequests connected />
      </MemoryRouter>
    );

    expect(await screen.findByText("Oscilloscope")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: /cancel request/i }));

    await waitFor(() => {
      expect(borrowingService.cancelBorrowingRequest).toHaveBeenCalledWith(1);
      expect(screen.getByText("Cancelled")).toBeInTheDocument();
    });
  });

  it("fetches incoming requests and approves a pending request", async () => {
    borrowingService.getIncomingBorrowingRequests.mockResolvedValueOnce([
      {
        requestId: 7,
        equipmentId: 20,
        equipmentTitle: "Soldering Station",
        borrowerName: "Alice Student",
        requestedDurationDays: 3,
        approvedDurationDays: null,
        status: "Pending",
        requestedAt: "2026-12-01T12:00:00Z",
      },
    ]);
    borrowingService.approveBorrowingRequest.mockResolvedValueOnce({
      requestId: 7,
      equipmentId: 20,
      equipmentTitle: "Soldering Station",
      borrowerName: "Alice Student",
      requestedDurationDays: 3,
      approvedDurationDays: 3,
      status: "Approved",
      requestedAt: "2026-12-01T12:00:00Z",
    });

    render(
      <MemoryRouter>
        <IncomingRequests connected />
      </MemoryRouter>
    );

    expect(await screen.findByText("Soldering Station")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: /approve request/i }));
    fireEvent.click(screen.getByRole("button", { name: /review approval/i }));
    fireEvent.click(screen.getByRole("button", { name: /confirm approval/i }));

    await waitFor(() => {
      expect(borrowingService.approveBorrowingRequest).toHaveBeenCalledWith(7, 3);
      expect(screen.getByText("Approved")).toBeInTheDocument();
    });
  });
});
