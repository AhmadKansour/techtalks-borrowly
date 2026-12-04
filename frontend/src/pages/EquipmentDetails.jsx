import { useEffect, useState } from "react";
import { useAuth } from "../context/AuthContext";
import { Link, useNavigate, useParams } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import BorrowingRequestForm from "../components/BorrowingRequestForm";
import {
  getCategories,
  getEquipmentById,
  removeEquipment,
  updateEquipment,
} from "../services/equipment";
import { extractApiError } from "../services/api";

export default function EquipmentDetails() {
  const { id } = useParams();

  return <EquipmentDetailsContent key={id} id={id} />;
}

function EquipmentDetailsContent({ id }) {
  const { user } = useAuth();
  const navigate = useNavigate();
  const [requestFormOpen, setRequestFormOpen] = useState(false);
  const [requestSuccess, setRequestSuccess] = useState("");
  const [editing, setEditing] = useState(false);
  const [categories, setCategories] = useState([]);
  const [editForm, setEditForm] = useState({ title: "", description: "", categoryId: "" });
  const [ownerBusy, setOwnerBusy] = useState(false);
  const [ownerError, setOwnerError] = useState("");
  const [confirmRemove, setConfirmRemove] = useState(false);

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
              <div className="equipment-owner-controls">
                <p>You are the owner of this equipment.</p>

                {ownerError && (
                  <p role="alert" className="equipment-error">
                    {ownerError}
                  </p>
                )}

                {!editing ? (
                  <div className="borrowing-decision-actions">
                    <button
                      type="button"
                      className="equipment-secondary-button"
                      onClick={async () => {
                        setOwnerError("");
                        if (categories.length === 0) {
                          try {
                            const cats = await getCategories();
                            setCategories(Array.isArray(cats) ? cats : []);
                          } catch {
                            // Keep fallback category id
                          }
                        }
                        setEditForm({
                          title: equipment.title,
                          description: equipment.description,
                          categoryId: String(equipment.categoryId),
                        });
                        setEditing(true);
                      }}
                    >
                      Edit Equipment
                    </button>

                    {!confirmRemove ? (
                      <button
                        type="button"
                        className="borrowing-danger-button"
                        disabled={!isAvailable}
                        title={isAvailable ? "Remove equipment listing" : "Cannot remove while on loan"}
                        onClick={() => {
                          setOwnerError("");
                          setConfirmRemove(true);
                        }}
                      >
                        Remove Equipment
                      </button>
                    ) : (
                      <>
                        <button
                          type="button"
                          className="borrowing-danger-button"
                          disabled={ownerBusy}
                          onClick={async () => {
                            setOwnerBusy(true);
                            setOwnerError("");
                            try {
                              await removeEquipment(equipment.equipmentId);
                              navigate("/equipment", { replace: true });
                            } catch (err) {
                              setOwnerError(extractApiError(err, "Unable to remove equipment.").message);
                              setConfirmRemove(false);
                            } finally {
                              setOwnerBusy(false);
                            }
                          }}
                        >
                          {ownerBusy ? "Removing..." : "Confirm Remove"}
                        </button>
                        <button
                          type="button"
                          className="equipment-secondary-button"
                          disabled={ownerBusy}
                          onClick={() => setConfirmRemove(false)}
                        >
                          Cancel
                        </button>
                      </>
                    )}
                  </div>
                ) : (
                  <form
                    className="borrowing-dispute-form"
                    onSubmit={async (e) => {
                      e.preventDefault();
                      setOwnerBusy(true);
                      setOwnerError("");
                      try {
                        const updated = await updateEquipment(equipment.equipmentId, {
                          rowVersion: equipment.rowVersion,
                          categoryId: Number(editForm.categoryId),
                          title: editForm.title.trim(),
                          description: editForm.description.trim(),
                        });
                        setResult({ id, equipment: updated });
                        setEditing(false);
                      } catch (err) {
                        setOwnerError(extractApiError(err, "Unable to update equipment.").message);
                      } finally {
                        setOwnerBusy(false);
                      }
                    }}
                  >
                    <label htmlFor="edit-equipment-title">Title</label>
                    <input
                      id="edit-equipment-title"
                      type="text"
                      required
                      maxLength={120}
                      value={editForm.title}
                      onChange={(e) => setEditForm((prev) => ({ ...prev, title: e.target.value }))}
                    />

                    {categories.length > 0 && (
                      <>
                        <label htmlFor="edit-equipment-category">Category</label>
                        <select
                          id="edit-equipment-category"
                          value={editForm.categoryId}
                          onChange={(e) => setEditForm((prev) => ({ ...prev, categoryId: e.target.value }))}
                        >
                          {categories.map((cat) => (
                            <option key={cat.categoryId} value={cat.categoryId}>
                              {cat.name}
                            </option>
                          ))}
                        </select>
                      </>
                    )}

                    <label htmlFor="edit-equipment-description">Description</label>
                    <textarea
                      id="edit-equipment-description"
                      rows={4}
                      required
                      maxLength={2000}
                      value={editForm.description}
                      onChange={(e) => setEditForm((prev) => ({ ...prev, description: e.target.value }))}
                    />

                    <div className="borrowing-decision-actions">
                      <button type="submit" className="equipment-primary-button" disabled={ownerBusy}>
                        {ownerBusy ? "Saving..." : "Save Changes"}
                      </button>
                      <button
                        type="button"
                        className="equipment-secondary-button"
                        disabled={ownerBusy}
                        onClick={() => setEditing(false)}
                      >
                        Cancel
                      </button>
                    </div>
                  </form>
                )}
              </div>
            )}
          </div>
        </div>
      </main>
    </>
  );
}
