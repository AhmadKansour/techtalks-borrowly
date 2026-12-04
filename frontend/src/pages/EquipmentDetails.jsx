import { useEffect, useState } from "react";
import { useAuth } from "../context/AuthContext";
import { Link, useParams } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import BorrowingRequestForm from "../components/BorrowingRequestForm";
import { getEquipmentById } from "../services/equipment";
import { extractApiError } from "../services/api";

export default function EquipmentDetails() {
  const { id } = useParams();

  return <EquipmentDetailsContent key={id} id={id} />;
}

function EquipmentDetailsContent({ id }) {
  const { user } = useAuth();
  const [requestFormOpen, setRequestFormOpen] = useState(false);
  const [requestSuccess, setRequestSuccess] = useState("");

  const [result, setResult] = useState(null);

  useEffect(() => {
    let active = true;

    getEquipmentById(id)
      .then(data => {
        if (active) setResult({ id, equipment: data });
      })
      .catch(err => {
        if (active) {
          setResult({
            id,
            error: err.response?.status === 404
              ? "Equipment not found."
              : extractApiError(err).message
          });
        }
      });

    return () => { active = false; };
  }, [id]);

  const loading = result?.id !== id;
  const equipment = loading ? null : result.equipment;
  const error = loading ? "" : result.error;

  if (loading || error || !equipment) {
    return (
      <>
        <AppNavbar />
        <main className="equipment-page">
          <h2>{loading ? "Loading equipment..." : error || "Equipment not found."}</h2>
          <Link to="/equipment">Back to equipment</Link>
        </main>
      </>
    );
  }

  const isAvailable = equipment.availabilityStatus === "Available";
  const isOwner = user?.userId === equipment.ownerId;

  const canRequest =
    user?.role === "Student" &&
    user?.userId != null &&
    equipment.ownerId != null &&
    !isOwner &&
    isAvailable;

  return (
    <>
      <AppNavbar />

      <main className="equipment-page">
        <Link to="/equipment" className="equipment-back-link">
          Back to Equipment
        </Link>

        <div className="equipment-detail-layout">
          <div className="equipment-detail-image">
            <span>📦</span>
          </div>

          <div className="equipment-detail-info">
            <span className={`equipment-status ${isAvailable ? "available" : "unavailable"}`}>
              {isAvailable ? "Available" : "On Loan"}
            </span>

            <h1>{equipment.title}</h1>
            <p>Category: {equipment.categoryName}</p>

            <hr />

            <h2>Description</h2>
            <p>{equipment.description}</p>

            <h2>Availability</h2>
            <p>
              {isAvailable
                ? "This equipment is currently available for borrowing."
                : "This equipment is currently on loan."}
            </p>
            {canRequest && (
              <>
                {!requestFormOpen && (
                  <button
                    type="button"
                    className="equipment-primary-button"
                    onClick={() => setRequestFormOpen(true)}
                  >
                    Request Equipment
                  </button>
                )}

                {requestFormOpen && (
                  <BorrowingRequestForm
                    key={`${user.userId}:${equipment.equipmentId}`}
                    equipmentId={equipment.equipmentId}
                    equipmentTitle={equipment.title}
                    onCancel={() => setRequestFormOpen(false)}
                    onSuccess={() => {
                      setRequestFormOpen(false);
                      setRequestSuccess("Borrowing request submitted! The owner will review it shortly.");
                    }}
                  />
                )}

                {requestSuccess && (
                  <p role="status" className="auth-success" style={{ marginTop: "12px" }}>
                    {requestSuccess}{" "}
                    <Link to="/borrowing/outgoing">View My Borrowing Requests</Link>
                  </p>
                )}
              </>
            )}

            {isOwner && (
              <p>You are the owner of this equipment.</p>
            )}
          </div>
        </div>
      </main>
    </>
  );
}
