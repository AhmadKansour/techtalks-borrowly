
import { Link } from "react-router-dom";

export default function EquipmentCard({ equipment }) {
  const isAvailable = equipment.availabilityStatus === "Available";

  return (
    <article className="equipment-card">
      <div className="equipment-image">
        <span aria-hidden="true">&#128230;</span>
      </div>

      <div className="equipment-card-content">
        <span className={`equipment-status ${isAvailable ? "available" : "unavailable"}`}>
          {isAvailable ? "Available" : "On Loan"}
        </span>

        <h3>{equipment.title}</h3>
        <p>{equipment.categoryName}</p>
        <p>{equipment.description}</p>

        <Link
          to={`/equipment/${equipment.equipmentId}`}
          className="equipment-details-button"
        >
          View Details
        </Link>
      </div>
    </article>
  );
}
