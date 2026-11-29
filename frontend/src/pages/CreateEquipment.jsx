import { useState } from "react";
import { useNavigate } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import { createEquipment } from "../services/equipment";

export default function CreateEquipment() {
  const navigate = useNavigate();

  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [error, setError] = useState("");

  const categories = [
    { id: 1, name: "Electronics" },
    { id: 2, name: "Calculators" },
    { id: 3, name: "Networking" },
    { id: 4, name: "Computers" },
  ];

  function handleSubmit(e) {
    e.preventDefault();

    if (!title.trim() || !description.trim() || !categoryId) {
      setError("Please complete all fields.");
      return;
    }

    const newEquipment = {
      equipmentId: Date.now(),
      title: title.trim(),
      description: description.trim(),
      categoryId: Number(categoryId),
      category: categories.find(
        cat => cat.id === Number(categoryId)
      ).name,
      availabilityStatus: "Available",
      images: [],
    };

    createEquipment(newEquipment);
    navigate("/equipment");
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
              required
            >
              <option value="">Select a category</option>
              {categories.map(cat => (
                <option key={cat.id} value={cat.id}>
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

            {error && <p className="equipment-error">{error}</p>}

            <button type="submit" className="equipment-primary-button">
              Publish Listing
            </button>

            <button
              type="button"
              className="equipment-secondary-button"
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