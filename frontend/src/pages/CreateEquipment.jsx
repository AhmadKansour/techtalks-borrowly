import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import { createEquipment, getCategories } from "../services/equipment";
import { extractApiError } from "../services/api";

export default function CreateEquipment() {
  const navigate = useNavigate();
  const submittingRef = useRef(false);

  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [categories, setCategories] = useState([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);

  useEffect(() => {
    let active = true;

    getCategories()
      .then(data => {
        if (active) setCategories(data);
      })
      .catch(err => {
        if (active) setError(extractApiError(err).message);
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => { active = false; };
  }, []);

  async function handleSubmit(e) {
    e.preventDefault();

    if (submittingRef.current) return;

    if (!title.trim() || !description.trim() || !categoryId) {
      setError("Please complete all fields.");
      return;
    }

    submittingRef.current = true;
    setSubmitting(true);
    setError("");

    try {
      const equipment = await createEquipment({
        title: title.trim(),
        description: description.trim(),
        categoryId: Number(categoryId)
      });

      navigate(`/equipment/${equipment.equipmentId}`, {
        replace: true
      });
    } catch (err) {
      setError(extractApiError(err).message);
    } finally {
      submittingRef.current = false;
      setSubmitting(false);
    }
  }

  return (
    <>
      <AppNavbar />

      <main className="equipment-page">
        <div className="equipment-form-container">
          <h1>List Your Equipment</h1>
          <p>Help fellow students by sharing your equipment.</p>

          <form className="equipment-form" onSubmit={handleSubmit}>
            <label htmlFor="title">Equipment Title</label>
            <input
              id="title"
              type="text"
              placeholder="e.g. Arduino Starter Kit"
              value={title}
              maxLength={120}
              onChange={e => setTitle(e.target.value)}
              required
            />

            <label htmlFor="category">Category</label>
            <select
              id="category"
              value={categoryId}
              onChange={e => setCategoryId(e.target.value)}
              disabled={loading || submitting}
              required
            >
              <option value="">
                {loading ? "Loading categories..." : "Select a category"}
              </option>
              {categories.map(cat => (
                <option key={cat.categoryId} value={cat.categoryId}>
                  {cat.name}
                </option>
              ))}
            </select>

            <label htmlFor="description">Description</label>
            <textarea
              id="description"
              placeholder="Describe your equipment..."
              value={description}
              maxLength={2000}
              onChange={e => setDescription(e.target.value)}
              rows={5}
              required
            />

            {error && (
              <p role="alert" className="equipment-error">{error}</p>
            )}

            <button
              type="submit"
              className="equipment-primary-button"
              disabled={loading || submitting || categories.length === 0}
            >
              {submitting ? "Publishing..." : "Publish Listing"}
            </button>

            <button
              type="button"
              className="equipment-secondary-button"
              disabled={submitting}
              onClick={() => navigate("/equipment")}
            >
              Cancel
            </button>
          </form>
        </div>
      </main>
    </>
  );
}
