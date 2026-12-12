import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import Notifications from "../pages/Notifications";
import api from "../services/api";

vi.mock("../context/AuthContext", () => ({
  useAuth: () => ({
    user: { userId: 10, fullName: "Student One", role: "Student" },
    isAdmin: false,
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
    },
  };
});

describe("Notifications page", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("loads inbox notifications, automatically marks unread items as read on open, and sends a direct notification", async () => {
    api.get.mockImplementation((url) => {
      if (url === "/v1/notifications") {
        return Promise.resolve({
          data: {
            unreadCount: 1,
            items: [
              {
                notificationId: 1,
                type: "BorrowingApproved",
                title: "Borrowing Request Approved",
                message: "Your request for DSLR Camera was approved.",
                senderName: "Owner User",
                relatedEntityType: "BorrowingRequest",
                relatedEntityId: 9,
                isRead: false,
                createdAt: "2026-12-07T10:00:00Z",
              },
            ],
          },
        });
      }
      if (url === "/v1/notifications/recipients") {
        return Promise.resolve({
          data: [
            {
              userId: 22,
              fullName: "Owner User",
              email: "owner@test.edu",
              role: "Student",
            },
          ],
        });
      }
      if (url === "/v1/notifications/unread-count") {
        return Promise.resolve({ data: { unreadCount: 0 } });
      }
      return Promise.resolve({ data: {} });
    });

    api.post.mockImplementation((url) => {
      if (url === "/v1/notifications/read-all") {
        return Promise.resolve({ data: { markedCount: 1 } });
      }
      if (url === "/v1/notifications") {
        return Promise.resolve({
          data: {
            notificationId: 2,
            title: "Pickup Time",
            message: "See you at 3 PM.",
          },
        });
      }
      return Promise.resolve({ data: {} });
    });

    render(
      <MemoryRouter>
        <Notifications />
      </MemoryRouter>
    );

    await waitFor(() => {
      expect(screen.getByText("Borrowing Request Approved")).toBeInTheDocument();
    });

    await waitFor(() => {
      expect(api.post).toHaveBeenCalledWith("/v1/notifications/read-all");
    });

    expect(screen.queryByRole("button", { name: "Mark as read" })).not.toBeInTheDocument();

    fireEvent.change(screen.getByLabelText("Recipient"), { target: { value: "22" } });
    fireEvent.change(screen.getByLabelText("Title"), { target: { value: "Pickup Time" } });
    fireEvent.change(screen.getByLabelText("Message"), { target: { value: "See you at 3 PM." } });
    fireEvent.click(screen.getByRole("button", { name: "Send Notification" }));

    await waitFor(() => {
      expect(api.post).toHaveBeenCalledWith("/v1/notifications", {
        recipientUserId: 22,
        title: "Pickup Time",
        message: "See you at 3 PM.",
      });
    });

    expect(screen.getByText("Notification sent.")).toBeInTheDocument();
  });
});

describe("Borrowing notification navigation", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it.each([
    ["BorrowingRequested", "incoming", "/borrowing/incoming"],
    ["BorrowingApproved", "outgoing", "/borrowing/outgoing"],
    ["BorrowingRejected", "outgoing", "/borrowing/outgoing"],
    ["BorrowingCancelled", "incoming", "/borrowing/incoming"],
    ["HandoverConfirmed", "incoming", "/borrowing/incoming"],
    ["HandoverConfirmed", "outgoing", "/borrowing/outgoing"],
    ["ReturnConfirmed", "incoming", "/borrowing/incoming"],
    ["ReturnConfirmed", "outgoing", "/borrowing/outgoing"],
    ["DirectMessage", "incoming", "/borrowing/incoming"],
    ["DirectMessage", "outgoing", "/borrowing/outgoing"],
    ["DisputeResolved", "incoming", "/borrowing/incoming"],
    ["DisputeResolved", "outgoing", "/borrowing/outgoing"],
  ])("routes %s for %s requests correctly", async (type, direction, expectedRoute) => {
    api.get.mockImplementation(async (url) => {
      if (url === "/v1/notifications") {
        return {
          data: {
            unreadCount: 0,
            items: [{
              notificationId: 1,
              type,
              title: "Borrowing activity",
              message: "Test notification",
              senderName: "Test User",
              relatedEntityType: "BorrowingRequest",
              relatedEntityId: 9,
              isRead: true,
              createdAt: "2026-12-12T10:00:00Z",
            }],
          },
        };
      }

      if (url === `/v1/borrowing-requests/${direction}`) {
        return { data: [{ requestId: 9 }] };
      }

      return { data: [] };
    });

    render(
      <MemoryRouter>
        <Notifications />
      </MemoryRouter>
    );

    const link = await screen.findByRole("link", {
      name: "View Requests",
    });

    expect(link).toHaveAttribute("href", expectedRoute);
  });
});