import { describe, expect, it, vi } from "vitest";
import {
  fireEvent,
  render,
  screen,
  within
} from "@testing-library/react";
import {
  MemoryRouter,
  useLocation
} from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import { useAuth } from "../context/AuthContext";

vi.mock("../context/AuthContext", () => ({
  useAuth: vi.fn()
}));

function LocationDisplay() {
  const location = useLocation();

  return (
    <div data-testid="current-location">
      {location.pathname}
    </div>
  );
}

function renderNavbar(
  role = "Student",
  pathname = "/profile"
) {
  vi.mocked(useAuth).mockReturnValue({
    user: role
      ? {
          fullName: "Example User",
          role
        }
      : null,
    isAdmin: role === "Admin",
    logout: vi.fn()
  });

  render(
    <MemoryRouter initialEntries={[pathname]}>
      <AppNavbar />
      <LocationDisplay />
    </MemoryRouter>
  );

  return within(
    screen.getByRole("navigation", {
      name: "Primary navigation"
    })
  );
}

describe("AppNavbar borrowing navigation", () => {
  it("displays all four student navigation links", () => {
    const nav = renderNavbar();

    expect(nav.getByRole("link", {
      name: "Browse Equipment"
    })).toBeInTheDocument();

    expect(nav.getByRole("link", {
      name: "My Borrowing Requests"
    })).toBeInTheDocument();

    expect(nav.getByRole("link", {
      name: "Incoming Requests"
    })).toBeInTheDocument();

    expect(nav.getByRole("link", {
      name: "My Profile"
    })).toBeInTheDocument();
  });

  it("links outgoing requests to the correct route", () => {
    const nav = renderNavbar();

    expect(nav.getByRole("link", {
      name: "My Borrowing Requests"
    })).toHaveAttribute(
      "href",
      "/borrowing/outgoing"
    );
  });

  it("links incoming requests to the correct route", () => {
    const nav = renderNavbar();

    expect(nav.getByRole("link", {
      name: "Incoming Requests"
    })).toHaveAttribute(
      "href",
      "/borrowing/incoming"
    );
  });

  it.each(["Admin", null, "Unknown"])(
    "hides student navigation for role %s",
    role => {
      const nav = renderNavbar(role);

      expect(nav.queryByRole("link", {
        name: "Browse Equipment"
      })).not.toBeInTheDocument();

      expect(nav.queryByRole("link", {
        name: "My Borrowing Requests"
      })).not.toBeInTheDocument();

      expect(nav.queryByRole("link", {
        name: "Incoming Requests"
      })).not.toBeInTheDocument();
    }
  );

  it("preserves admin navigation", () => {
    const nav = renderNavbar("Admin", "/admin");

    expect(nav.getByRole("link", {
      name: "Admin Dashboard"
    })).toHaveClass("active");

    expect(nav.getByRole("link", {
      name: "My Profile"
    })).toBeInTheDocument();
  });

  it("does not show the admin dashboard to students", () => {
    const nav = renderNavbar();

    expect(nav.queryByRole("link", {
      name: "Admin Dashboard"
    })).not.toBeInTheDocument();
  });

  it.each([
    ["/borrowing/outgoing", "My Borrowing Requests"],
    ["/borrowing/incoming", "Incoming Requests"],
    ["/equipment", "Browse Equipment"],
    ["/equipment/10", "Browse Equipment"],
    ["/equipment/create", "Browse Equipment"]
  ])(
    "highlights the correct link on %s",
    (pathname, linkName) => {
      const nav = renderNavbar("Student", pathname);

      const activeLink = nav.getByRole("link", {
        name: linkName
      });

      expect(activeLink).toHaveClass("active");
      expect(activeLink).toHaveAttribute(
        "aria-current",
        "page"
      );

      expect(
        nav.getAllByRole("link").filter(
          link => link.classList.contains("active")
        )
      ).toHaveLength(1);
    }
  );

  it("preserves profile highlighting", () => {
    const nav = renderNavbar("Student", "/profile");

    expect(nav.getByRole("link", {
      name: "My Profile"
    })).toHaveClass("active");
  });

  it.each([
    ["My Borrowing Requests", "/borrowing/outgoing"],
    ["Incoming Requests", "/borrowing/incoming"]
  ])(
    "navigates correctly when clicking %s",
    (linkName, pathname) => {
      const nav = renderNavbar();

      fireEvent.click(
        nav.getByRole("link", {
          name: linkName
        })
      );

      expect(
        screen.getByTestId("current-location")
      ).toHaveTextContent(pathname);

      expect(nav.getByRole("link", {
        name: linkName
      })).toHaveClass("active");
    }
  );
});