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

  it("loads inbox notifications, marks one as read, and sends a direct notification", async () => {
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
        return Promise.resolve({ data: { unreadCount: 1 } });
      }
      return Promise.resolve({ data: {} });
    });

    api.post.mockImplementation((url) => {
      if (url === "/v1/notifications/1/read") {
        return Promise.resolve({
          data: {
            notificationId: 1,
            type: "BorrowingApproved",
            title: "Borrowing Request Approved",
            message: "Your request for DSLR Camera was approved.",
            senderName: "Owner User",
            relatedEntityType: "BorrowingRequest",
            relatedEntityId: 9,
            isRead: true,
            createdAt: "2026-12-07T10:00:00Z",
          },
        });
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

    fireEvent.click(screen.getByRole("button", { name: "Mark as read" }));
    await waitFor(() => {
      expect(api.post).toHaveBeenCalledWith("/v1/notifications/1/read");
    });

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
