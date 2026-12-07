import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import BorrowingChatModal from "../components/BorrowingChatModal";
import AdminDashboard from "../pages/AdminDashboard";
import api from "../services/api";

const mockConnection = {
  on: vi.fn(),
  start: vi.fn().mockResolvedValue(undefined),
  invoke: vi.fn().mockResolvedValue(undefined),
  stop: vi.fn().mockResolvedValue(undefined),
};

vi.mock("@microsoft/signalr", () => ({
  HubConnectionBuilder: vi.fn().mockImplementation(function () {
    return {
      withUrl: vi.fn().mockReturnThis(),
      withAutomaticReconnect: vi.fn().mockReturnThis(),
      configureLogging: vi.fn().mockReturnThis(),
      build: vi.fn(() => mockConnection),
    };
  }),
  LogLevel: { Warning: 3 },
}));

vi.mock("../context/AuthContext", () => ({
  useAuth: () => ({
    user: { userId: 10, fullName: "Student Borrower", role: "Student" },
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
      put: vi.fn(),
      delete: vi.fn(),
    },
  };
});

describe("Borrowing Chat & Admin Moderation", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("loads chat history, sends message over SignalR, and allows requesting admin review", async () => {
    api.get.mockResolvedValue({
      data: {
        requestId: 7,
        equipmentTitle: "Projector",
        borrowerName: "Student Borrower",
        ownerName: "Owner Student",
        isAdminReviewRequested: false,
        isBlocked: false,
        isDeleted: false,
        messages: [
          {
            chatMessageId: 1,
            requestId: 7,
            senderUserId: 20,
            senderName: "Owner Student",
            content: "Hello, when can you pick it up?",
            sentAt: "2026-12-07T10:00:00Z",
          },
        ],
      },
    });

    api.post.mockResolvedValue({
      data: {
        requestId: 7,
        equipmentTitle: "Projector",
        borrowerName: "Student Borrower",
        ownerName: "Owner Student",
        isAdminReviewRequested: true,
        adminReviewReason: "Need admin review",
        isBlocked: false,
        isDeleted: false,
        messages: [],
      },
    });

    render(<BorrowingChatModal requestId={7} onClose={vi.fn()} />);

    await waitFor(() => {
      expect(screen.getByText("Hello, when can you pick it up?")).toBeInTheDocument();
    });

    fireEvent.change(screen.getByLabelText("Chat message"), {
      target: { value: "At 4 PM today!" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Send" }));

    await waitFor(() => {
      expect(mockConnection.invoke).toHaveBeenCalledWith("SendMessage", 7, "At 4 PM today!");
    });

    fireEvent.click(screen.getByRole("button", { name: "Request Admin Review" }));
    fireEvent.change(screen.getByLabelText("Why should an administrator review this chat?"), {
      target: { value: "Need admin review" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Submit Review Request" }));

    await waitFor(() => {
      expect(api.post).toHaveBeenCalledWith("/v1/borrowing-requests/7/chat/report", {
        reason: "Need admin review",
      });
    });
  });

  it("lets Admin view, stop, and delete flagged chats in Chat Moderation tab", async () => {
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
      if (url === "/admin/chats") {
        return Promise.resolve({
          data: [
            {
              requestId: 33,
              equipmentTitle: "3D Printer",
              borrowerName: "Bob",
              ownerName: "Alice",
              adminReviewReason: "Abusive language",
              isBlocked: false,
              messageCount: 3,
            },
          ],
        });
      }
      return Promise.resolve({ data: {} });
    });

    api.post.mockResolvedValue({
      data: {
        requestId: 33,
        isBlocked: true,
        blockReason: "Violation confirmed.",
      },
    });
    api.delete.mockResolvedValue({});

    render(
      <MemoryRouter>
        <AdminDashboard />
      </MemoryRouter>
    );

    fireEvent.click(screen.getByRole("tab", { name: "Chat Moderation" }));

    await waitFor(() => {
      expect(screen.getByText("3D Printer")).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole("button", { name: "Stop Chat" }));
    fireEvent.change(screen.getByLabelText("Reason for stopping chat"), {
      target: { value: "Violation confirmed." },
    });
    fireEvent.click(screen.getByRole("button", { name: "Confirm Stop Chat" }));

    await waitFor(() => {
      expect(api.post).toHaveBeenCalledWith("/admin/chats/33/block", {
        reason: "Violation confirmed.",
      });
    });

    fireEvent.click(screen.getByRole("button", { name: "Delete Chat" }));
    await waitFor(() => {
      expect(api.delete).toHaveBeenCalledWith("/admin/chats/33");
    });
  });
});
