import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import BorrowingRequestCard from "../components/BorrowingRequestCard";
import AdminDashboard from "../pages/AdminDashboard";
import IncomingRequests from "../pages/IncomingRequests";
import OutgoingRequests from "../pages/OutgoingRequests";
import api from "../services/api";

vi.mock("../context/AuthContext", () => ({
  useAuth: () => ({
    user: { userId: 99, fullName: "Admin User", role: "Admin" },
    logout: vi.fn(),
  }),
}));

vi.mock("../services/api", async () => {
  const actual = await vi.importActual("../services/api");
  return {
    ...actual,
    default: {
      get: vi.fn(),
      post: vi.fn(),
      put: vi.fn(),
      delete: vi.fn(),
    },
  };
});

describe("Handover, Return, and Dispute UI", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("shows handover confirmation button for Approved request and calls onConfirmHandover", async () => {
    const onConfirmHandover = vi.fn().mockResolvedValue(undefined);

    render(
      <MemoryRouter>
        <BorrowingRequestCard
          direction="outgoing"
          onConfirmHandover={onConfirmHandover}
          request={{
            requestId: 12,
            equipmentId: 5,
            equipmentTitle: "DSLR Camera",
            status: "Approved",
            requestedDurationDays: 4,
            approvedDurationDays: 4,
            requestedAt: "2026-04-01T10:00:00Z",
            borrowerHandoverConfirmedAt: null,
            ownerHandoverConfirmedAt: "2026-04-01T11:00:00Z",
          }}
        />
      </MemoryRouter>
    );

    expect(screen.getByText(/Borrower Pending/i)).toBeInTheDocument();
    expect(screen.getByText(/Owner Confirmed/i)).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Confirm Handover" }));
    await waitFor(() => {
      expect(onConfirmHandover).toHaveBeenCalledWith(12);
    });
  });

  it("allows submitting a return dispute and hides Confirm Return when dispute is Open", async () => {
    const onOpenDispute = vi.fn().mockResolvedValue(undefined);

    const { rerender } = render(
      <MemoryRouter>
        <BorrowingRequestCard
          direction="incoming"
          onConfirmReturn={vi.fn()}
          onOpenDispute={onOpenDispute}
          request={{
            requestId: 15,
            equipmentId: 7,
            equipmentTitle: "Studio Mic",
            borrowerName: "Alice",
            status: "HandedOver",
            requestedDurationDays: 3,
            approvedDurationDays: 3,
            requestedAt: "2026-04-01T10:00:00Z",
            disputeStatus: "None",
          }}
        />
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole("button", { name: "Report Dispute" }));
    fireEvent.change(screen.getByLabelText("Describe the issue"), {
      target: { value: "Pop filter missing." },
    });
    fireEvent.click(screen.getByRole("button", { name: "Submit Dispute" }));

    await waitFor(() => {
      expect(onOpenDispute).toHaveBeenCalledWith(15, "Pop filter missing.");
    });

    rerender(
      <MemoryRouter>
        <BorrowingRequestCard
          direction="incoming"
          onConfirmReturn={vi.fn()}
          onOpenDispute={onOpenDispute}
          request={{
            requestId: 15,
            equipmentId: 7,
            equipmentTitle: "Studio Mic",
            borrowerName: "Alice",
            status: "HandedOver",
            requestedDurationDays: 3,
            approvedDurationDays: 3,
            requestedAt: "2026-04-01T10:00:00Z",
            disputeStatus: "Open",
            disputeReason: "Pop filter missing.",
          }}
        />
      </MemoryRouter>
    );

    expect(screen.getByText(/Pop filter missing\./i)).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Confirm Return" })).not.toBeInTheDocument();
  });

  it("lets Admin view and resolve disputes in AdminDashboard Return Disputes tab", async () => {
    api.get.mockImplementation((url) => {
      if (url === "/admin/dashboard") {
        return Promise.resolve({
          data: {
            totalUsers: 2,
            activeUsers: 2,
            suspendedUsers: 0,
            unverifiedUsers: 0,
            studentCount: 1,
            adminCount: 1,
          },
        });
      }
      if (url === "/admin/users") {
        return Promise.resolve({
          data: { items: [], totalCount: 0, page: 1, pageSize: 10, totalPages: 1 },
        });
      }
      if (url === "/admin/disputes") {
        return Promise.resolve({
          data: [
            {
              requestId: 42,
              equipmentTitle: "Oscilloscope",
              borrowerName: "Bob",
              ownerName: "Carol",
              disputeStatus: "Open",
              disputeReason: "Probe cable damaged.",
              returnCompletedAt: null,
            },
          ],
        });
      }
      return Promise.resolve({ data: {} });
    });

    api.post.mockResolvedValue({
      data: {
        requestId: 42,
        equipmentTitle: "Oscilloscope",
        borrowerName: "Bob",
        ownerName: "Carol",
        disputeStatus: "Resolved",
        disputeReason: "Probe cable damaged.",
        resolutionNote: "Borrower agreed to replace probe.",
        returnCompletedAt: "2026-04-03T12:00:00Z",
      },
    });

    render(
      <MemoryRouter>
        <AdminDashboard />
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole("tab", { name: "Return Disputes" }));

    await waitFor(() => {
      expect(screen.getByText("Oscilloscope")).toBeInTheDocument();
    });
    expect(screen.getByText("Probe cable damaged.")).toBeInTheDocument();

    fireEvent.click(screen.getByRole("button", { name: "Resolve" }));
    fireEvent.change(screen.getByLabelText("Resolution note"), {
      target: { value: "Borrower agreed to replace probe." },
    });
    fireEvent.click(screen.getByRole("button", { name: "Submit Resolution" }));

    await waitFor(() => {
      expect(api.post).toHaveBeenCalledWith("/admin/disputes/42/resolve", {
        resolutionNote: "Borrower agreed to replace probe.",
        finalizeReturn: true,
      });
    });

    expect(screen.getByText("Finalized")).toBeInTheDocument();
  });
});

describe("MVP action error regressions", () => {
  const request = {
    requestId: 71,
    equipmentId: 21,
    equipmentTitle: "Regression Test Calculator",
    borrowerName: "Alice",
    ownerName: "Bob",
    status: "HandedOver",
    requestedDurationDays: 7,
    approvedDurationDays: 7,
    requestedAt: "2026-12-01T12:00:00Z",
    disputeStatus: "None",
  };

  beforeEach(() => {
    vi.resetAllMocks();
  });

  it("keeps disputes visible when the active admin tab is clicked again", async () => {
    api.get.mockImplementation((url) => {
      if (url === "/admin/dashboard") {
        return Promise.resolve({
          data: {
            totalUsers: 2,
            activeUsers: 2,
            suspendedUsers: 0,
            unverifiedUsers: 0,
            studentCount: 1,
            adminCount: 1,
          },
        });
      }

      if (url === "/admin/users") {
        return Promise.resolve({
          data: {
            items: [],
            totalCount: 0,
            page: 1,
            pageSize: 10,
            totalPages: 1,
          },
        });
      }

      if (url === "/admin/disputes") {
        return Promise.resolve({
          data: [{
            ...request,
            disputeStatus: "Open",
            disputeReason: "Return delayed.",
          }],
        });
      }

      return Promise.resolve({ data: {} });
    });

    render(
      <MemoryRouter>
        <AdminDashboard />
      </MemoryRouter>
    );

    const tab = screen.getByRole("tab", {
      name: "Return Disputes",
    });

    fireEvent.click(tab);

    await screen.findByText(request.equipmentTitle);

    fireEvent.click(tab);

    expect(
      screen.getByText(request.equipmentTitle)
    ).toBeInTheDocument();

    expect(
      api.get.mock.calls.filter(
        ([url]) => url === "/admin/disputes"
      )
    ).toHaveLength(1);
  });

  it.each([
    ["incoming", IncomingRequests],
    ["outgoing", OutgoingRequests],
  ])("preserves the %s request list after a failed dispute", async (_, Page) => {
    api.get.mockResolvedValue({ data: [request] });
    api.post.mockRejectedValue(new Error("Request failed"));

    render(
      <MemoryRouter>
        <Page connected />
      </MemoryRouter>
    );

    await screen.findByText(request.equipmentTitle);

    fireEvent.click(
      screen.getByRole("button", { name: "Report Dispute" })
    );

    fireEvent.change(screen.getByLabelText("Describe the issue"), {
      target: { value: "Equipment has not been returned." },
    });

    fireEvent.click(
      screen.getByRole("button", { name: "Submit Dispute" })
    );

    await screen.findByRole("alert");

    expect(
      screen.getByText(request.equipmentTitle)
    ).toBeInTheDocument();

    expect(
      screen.getByLabelText("Describe the issue")
    ).toHaveValue("Equipment has not been returned.");

    expect(
      screen.getByRole("button", { name: "Submit Dispute" })
    ).toBeEnabled();
  });

  it("preserves the dispute reason when submission reports failure", async () => {
    const onOpenDispute = vi.fn().mockResolvedValue(false);

    render(
      <MemoryRouter>
        <BorrowingRequestCard
          request={request}
          onOpenDispute={onOpenDispute}
        />
      </MemoryRouter>
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Report Dispute" })
    );

    fireEvent.change(screen.getByLabelText("Describe the issue"), {
      target: { value: "Equipment damaged." },
    });

    fireEvent.click(
      screen.getByRole("button", { name: "Submit Dispute" })
    );

    await waitFor(() => {
      expect(
        screen.getByRole("button", { name: "Submit Dispute" })
      ).toBeEnabled();
    });

    expect(onOpenDispute).toHaveBeenCalledWith(
      71,
      "Equipment damaged."
    );

    expect(
      screen.getByLabelText("Describe the issue")
    ).toHaveValue("Equipment damaged.");
  });

  it("closes the dispute form after a successful retry", async () => {
    const onOpenDispute = vi.fn()
      .mockResolvedValueOnce(false)
      .mockResolvedValueOnce(undefined);

    render(
      <MemoryRouter>
        <BorrowingRequestCard
          request={request}
          onOpenDispute={onOpenDispute}
        />
      </MemoryRouter>
    );

    fireEvent.click(
      screen.getByRole("button", { name: "Report Dispute" })
    );

    fireEvent.change(screen.getByLabelText("Describe the issue"), {
      target: { value: "Equipment damaged." },
    });

    fireEvent.click(
      screen.getByRole("button", { name: "Submit Dispute" })
    );

    await waitFor(() => {
      expect(
        screen.getByRole("button", { name: "Submit Dispute" })
      ).toBeEnabled();
    });

    fireEvent.click(
      screen.getByRole("button", { name: "Submit Dispute" })
    );

    await waitFor(() => {
      expect(
        screen.queryByLabelText("Describe the issue")
      ).not.toBeInTheDocument();
    });

    expect(onOpenDispute).toHaveBeenCalledTimes(2);

    expect(onOpenDispute).toHaveBeenNthCalledWith(
      2,
      71,
      "Equipment damaged."
    );
  });
});
