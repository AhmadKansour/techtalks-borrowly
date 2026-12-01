import { beforeEach, describe, expect, it, vi } from "vitest";
import { fireEvent, render, screen } from "@testing-library/react";
import { Link, MemoryRouter, Route, Routes } from "react-router-dom";
import EquipmentDetails from "../pages/EquipmentDetails";
import { useAuth } from "../context/AuthContext";
import { getEquipmentById } from "../services/equipment";

vi.mock("../components/AppNavbar", () => ({
  default: () => <nav>Borrowly Navigation</nav>
}));

vi.mock("../context/AuthContext", () => ({
  useAuth: vi.fn()
}));

vi.mock("../services/equipment", () => ({
  getEquipmentById: vi.fn()
}));

const student = {
  userId: 1,
  role: "Student"
};

const equipment = {
  equipmentId: 10,
  ownerId: 2,
  title: "Arduino Starter Kit",
  categoryName: "Electronics",
  description: "Equipment for student projects.",
  availabilityStatus: "Available"
};

function renderDetails() {
  return render(
    <MemoryRouter initialEntries={["/equipment/10"]}>
      <Link to="/equipment/11">Next equipment</Link>

      <Routes>
        <Route
          path="/equipment/:id"
          element={<EquipmentDetails />}
        />
      </Routes>
    </MemoryRouter>
  );
}

describe("Equipment Borrowing Eligibility", () => {
  beforeEach(() => {
    vi.resetAllMocks();

    useAuth.mockReturnValue({ user: student });
    getEquipmentById.mockResolvedValue(equipment);
  });

  it("allows a student to request available equipment owned by another student", async () => {
    renderDetails();

    expect(
      await screen.findByRole("button", {
        name: "Request Equipment"
      })
    ).toBeInTheDocument();
  });

  it("prevents owners from requesting their own equipment", async () => {
    getEquipmentById.mockResolvedValue({
      ...equipment,
      ownerId: student.userId
    });

    renderDetails();

    expect(
      await screen.findByText(
        "You are the owner of this equipment."
      )
    ).toBeInTheDocument();

    expect(
      screen.queryByRole("button", {
        name: "Request Equipment"
      })
    ).not.toBeInTheDocument();
  });

  it("prevents requests for equipment that is on loan", async () => {
    getEquipmentById.mockResolvedValue({
      ...equipment,
      availabilityStatus: "OnLoan"
    });

    renderDetails();

    await screen.findByRole("heading", {
      name: equipment.title
    });

    expect(
      screen.queryByRole("button", {
        name: "Request Equipment"
      })
    ).not.toBeInTheDocument();
  });

  it("does not allow administrators to request equipment", async () => {
    useAuth.mockReturnValue({
      user: { userId: 3, role: "Admin" }
    });

    renderDetails();

    await screen.findByRole("heading", {
      name: equipment.title
    });

    expect(
      screen.queryByRole("button", {
        name: "Request Equipment"
      })
    ).not.toBeInTheDocument();
  });

  it("does not allow unauthenticated users to request equipment", async () => {
    useAuth.mockReturnValue({ user: null });

    renderDetails();

    await screen.findByRole("heading", {
      name: equipment.title
    });

    expect(
      screen.queryByRole("button", {
        name: "Request Equipment"
      })
    ).not.toBeInTheDocument();
  });

  it("opens and closes the borrowing request form", async () => {
    renderDetails();

    fireEvent.click(
      await screen.findByRole("button", {
        name: "Request Equipment"
      })
    );

    expect(
      screen.getByLabelText(/requested duration/i)
    ).toBeInTheDocument();

    fireEvent.click(
      screen.getByRole("button", { name: "Cancel" })
    );

    expect(
      screen.queryByLabelText(/requested duration/i)
    ).not.toBeInTheDocument();
  });

  it("resets the borrowing form when navigating to another equipment item", async () => {
    getEquipmentById.mockImplementation(id =>
      Promise.resolve(
        id === "10"
          ? equipment
          : {
              ...equipment,
              equipmentId: 11,
              title: "Scientific Calculator"
            }
      )
    );

    renderDetails();

    fireEvent.click(
      await screen.findByRole("button", {
        name: "Request Equipment"
      })
    );

    fireEvent.change(
      screen.getByLabelText(/requested duration/i),
      { target: { value: "7" } }
    );

    fireEvent.click(
      screen.getByRole("link", {
        name: "Next equipment"
      })
    );

    await screen.findByRole("heading", {
      name: "Scientific Calculator"
    });

    expect(
      screen.queryByLabelText(/requested duration/i)
    ).not.toBeInTheDocument();

    fireEvent.click(
      screen.getByRole("button", {
        name: "Request Equipment"
      })
    );

    expect(
      screen.getByLabelText(/requested duration/i)
    ).toHaveValue(null);
  });
});