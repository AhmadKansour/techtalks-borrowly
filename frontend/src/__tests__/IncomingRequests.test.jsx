import { describe, expect, it, vi } from "vitest";
import { render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import IncomingRequests from "../pages/IncomingRequests";

vi.mock("../components/AppNavbar", () => ({
  default: () => <nav>Borrowly Navigation</nav>
}));

const requests = [
  {
    requestId: 1,
    equipmentId: 10,
    equipmentTitle: "Arduino Starter Kit",
    requestedDurationDays: 7,
    approvedDurationDays: null,
    status: "Pending",
    requestedAt: "2026-12-01T12:00:00Z"
  },
  {
    requestId: 2,
    equipmentId: 11,
    equipmentTitle: "Scientific Calculator",
    requestedDurationDays: 14,
    approvedDurationDays: 10,
    status: "Approved",
    requestedAt: "2026-12-01T12:00:00Z"
  }
];

function renderPage(props = {}) {
  return render(
    <MemoryRouter>
      <IncomingRequests {...props} />
    </MemoryRouter>
  );
}

describe("Incoming Borrowing Requests", () => {
  it("displays the page title and description", () => {
    renderPage();

    expect(
      screen.getByRole("heading", {
        name: "Incoming Borrowing Requests"
      })
    ).toBeInTheDocument();

    expect(
      screen.getByText(
        "Manage borrowing requests for your equipment."
      )
    ).toBeInTheDocument();
  });

  it("displays the disconnected state by default", () => {
    renderPage();

    expect(
      screen.getByText("Incoming requests unavailable")
    ).toBeInTheDocument();

    expect(
      screen.queryByText("No incoming borrowing requests yet")
    ).not.toBeInTheDocument();
  });

  it("displays the loading state", () => {
    renderPage({ loading: true });

    expect(screen.getByRole("status")).toHaveTextContent(
      "Loading incoming borrowing requests..."
    );
  });

  it("displays the error state", () => {
    renderPage({
      connected: true,
      error: "Unable to retrieve incoming requests."
    });

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Unable to retrieve incoming requests."
    );
  });

  it("displays the empty state when connected", () => {
    renderPage({
      connected: true,
      requests: []
    });

    expect(
      screen.getByText("No incoming borrowing requests yet")
    ).toBeInTheDocument();
  });

  it("renders a single incoming request", () => {
    renderPage({
      connected: true,
      requests: [requests[0]]
    });

    const card = screen.getByRole("article");

    expect(
      within(card).getByText("Arduino Starter Kit")
    ).toBeInTheDocument();

    expect(
      within(card).getByText("Pending")
    ).toBeInTheDocument();

    expect(
      within(card).getByText("7 days")
    ).toBeInTheDocument();
  });

  it("displays borrower information on incoming request cards", () => {
    renderPage({
      connected: true,
      requests: [{
        ...requests[0],
        borrowerName: "Example Student"
      }]
    });

    const card = screen.getByRole("article");

    expect(within(card).getByText("Borrower"))
      .toBeInTheDocument();

    expect(within(card).getByText("Example Student"))
      .toBeInTheDocument();
  });

  it("renders multiple incoming requests", () => {
    renderPage({
      connected: true,
      requests
    });

    expect(screen.getAllByRole("article")).toHaveLength(2);

    expect(
      screen.getByText("Arduino Starter Kit")
    ).toBeInTheDocument();

    expect(
      screen.getByText("Scientific Calculator")
    ).toBeInTheDocument();
  });

  it("links to the equipment browsing page", () => {
    renderPage();

    expect(
      screen.getByRole("link", {
        name: "Browse Equipment"
      })
    ).toHaveAttribute("href", "/equipment");
  });

  it("links to the correct equipment details page", () => {
    renderPage({
      connected: true,
      requests: [requests[0]]
    });

    expect(
      screen.getByRole("link", {
        name: "View Equipment"
      })
    ).toHaveAttribute("href", "/equipment/10");
  });

  it("does not display request cards when disconnected", () => {
    renderPage({
      connected: false,
      requests
    });

    expect(
      screen.queryByRole("article")
    ).not.toBeInTheDocument();
  });

  it("does not display request cards while loading", () => {
    renderPage({
      connected: true,
      loading: true,
      requests
    });

    expect(
      screen.queryByRole("article")
    ).not.toBeInTheDocument();

    expect(screen.getByRole("status")).toBeInTheDocument();
  });

  it("does not display request cards when retrieval fails", () => {
    renderPage({
      connected: true,
      error: "Request retrieval failed.",
      requests
    });

    expect(
      screen.queryByRole("article")
    ).not.toBeInTheDocument();

    expect(screen.getByRole("alert")).toBeInTheDocument();
  });
});