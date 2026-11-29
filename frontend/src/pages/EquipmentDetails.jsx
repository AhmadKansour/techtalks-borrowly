import { Link, useParams } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import { getEquipmentById } from "../services/equipment";

export default function EquipmentDetails() {
  const { id } = useParams();

 const equipment = getEquipmentById(id);
  if (!equipment) {
    return (
      <>
        <AppNavbar />
        <main className="equipment-page">
          <h2>Equipment not found</h2>
          <Link to="/equipment">Back to equipment</Link>
        </main>
      </>
    );
  }

  const isAvailable =
    equipment.availabilityStatus === "Available";

  return (
    <>
      <AppNavbar />

      <main className="equipment-page">
        <Link to="/equipment" className="equipment-back-link">
          ← Back to Equipment
        </Link>

        <div className="equipment-detail-layout">
          <div className="equipment-detail-image">
            <span>📦</span>
          </div>

          <div className="equipment-detail-info">
            <span
              className={`equipment-status ${
                isAvailable ? "available" : "unavailable"
              }`}
            >
              {isAvailable ? "Available" : "On Loan"}
            </span>

            <h1>{equipment.title}</h1>
            <p>Category: {equipment.category}</p>

            <hr />

            <h2>Description</h2>
            <p>{equipment.description}</p>

            <h2>Availability</h2>
            <p>
              {isAvailable
                ? "This equipment is currently available for borrowing."
                : "This equipment is currently on loan."}
            </p>
          </div>
        </div>
      </main>
    </>
  );
}