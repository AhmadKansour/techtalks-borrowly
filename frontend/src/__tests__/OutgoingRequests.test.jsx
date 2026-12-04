import { describe, expect, it, vi } from "vitest";
import { render, screen, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import OutgoingRequests from "../pages/OutgoingRequests";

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
  },
  {
    requestId: 3,
    equipmentId: 12,
    equipmentTitle: "Engineering Textbook",
    requestedDurationDays: 1,
    approvedDurationDays: null,
    status: "Rejected",
    requestedAt: "2026-12-01T12:00:00Z"
  }
];

function renderPage(props = {}) {
  return render(
    <MemoryRouter>
      <OutgoingRequests {...props} />
    </MemoryRouter>
  );
}

describe("Outgoing Borrowing Requests", () => {
  it("displays the page title", () => {
    renderPage();

    expect(
      screen.getByRole("heading", {
        name: "My Borrowing Requests"
      })
    ).toBeInTheDocument();
  });

  it("displays the disconnected state by default", () => {
    renderPage();

    expect(
      screen.getByText("Borrowing requests unavailable")
    ).toBeInTheDocument();

    expect(
      screen.queryByText("No borrowing requests yet")
    ).not.toBeInTheDocument();
  });

  it("displays the loading state", () => {
    renderPage({ loading: true });

    expect(screen.getByRole("status")).toHaveTextContent(
      "Loading borrowing requests..."
    );
  });

  it("displays the error state", () => {
    renderPage({
      connected: true,
      error: "Unable to retrieve borrowing requests."
    });

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Unable to retrieve borrowing requests."
    );
  });

  it("displays the empty state when connected", () => {
    renderPage({ connected: true, requests: [] });

    expect(
      screen.getByText("No borrowing requests yet")
    ).toBeInTheDocument();
  });

  it("renders a card for every borrowing request", () => {
    renderPage({ connected: true, requests });

    expect(screen.getAllByRole("article")).toHaveLength(3);

    expect(
      screen.getByText("Arduino Starter Kit")
    ).toBeInTheDocument();

    expect(
      screen.getByText("Scientific Calculator")
    ).toBeInTheDocument();

    expect(
      screen.getByText("Engineering Textbook")
    ).toBeInTheDocument();
  });

  it("displays pending request details", () => {
    renderPage({
      connected: true,
      requests: [requests[0]]
    });

    const card = screen.getByRole("article");

    expect(within(card).getByText("Pending"))
      .toBeInTheDocument();

    expect(within(card).getByText("7 days"))
      .toBeInTheDocument();

    expect(within(card).getByText("Not approved yet"))
      .toBeInTheDocument();
  });

  it("displays requested and approved durations", () => {
    renderPage({
      connected: true,
      requests: [requests[1]]
    });

    const card = screen.getByRole("article");

    expect(within(card).getByText("Approved"))
      .toBeInTheDocument();

    expect(within(card).getByText("14 days"))
      .toBeInTheDocument();

    expect(within(card).getByText("10 days"))
      .toBeInTheDocument();
  });

  it("displays rejected status and singular duration", () => {
    renderPage({
      connected: true,
      requests: [requests[2]]
    });

    const card = screen.getByRole("article");

    expect(within(card).getByText("Rejected"))
      .toBeInTheDocument();

    expect(within(card).getByText("1 day"))
      .toBeInTheDocument();
  });

  it.each([
    ["Cancelled", "Cancelled", null],
    ["HandedOver", "Handed Over", 7],
    ["Returned", "Returned", 7]
  ])("renders a %s request card", (status, label, approvedDays) => {
    renderPage({
      connected: true,
      requests: [{
        ...requests[0],
        status,
        approvedDurationDays: approvedDays
      }]
    });

    const card = screen.getByRole("article");

    expect(within(card).getByText(label))
      .toBeInTheDocument();

    const expectedDuration = approvedDays === null
      ? "Not approved yet"
      : `${approvedDays} days`;

    const approvedLabel = within(card).getByText("Approved duration");

    expect(approvedLabel.parentElement)
      .toHaveTextContent(expectedDuration);
  });

  it("formats the request submission date", () => {
    renderPage({
      connected: true,
      requests: [requests[0]]
    });

    const expectedDate = new Date(
      requests[0].requestedAt
    ).toLocaleDateString();

    expect(
      screen.getByText(expectedDate)
    ).toBeInTheDocument();
  });

  it("links to the correct equipment details page", () => {
    renderPage({
      connected: true,
      requests: [requests[0]]
    });

    expect(
      screen.getByRole("link", { name: "View Equipment" })
    ).toHaveAttribute("href", "/equipment/10");
  });

  it("does not display request cards when disconnected", () => {
    renderPage({ connected: false, requests });

    expect(
      screen.queryByRole("article")
    ).not.toBeInTheDocument();
  });
});