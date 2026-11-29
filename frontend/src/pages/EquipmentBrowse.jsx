
import { useState } from "react";
import { Link } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import EquipmentCard from "../components/EquipmentCard";
import { getEquipment } from "../services/equipment";

export default function EquipmentBrowse() {
  const [search, setSearch] = useState("");
  const [category, setCategory] = useState("All");
  const mockEquipment = getEquipment();

  const categories = [
    "All",
    ...new Set(mockEquipment.map(item => item.category))
  ];

  const filteredEquipment = mockEquipment.filter(item =>
    item.title.toLowerCase().includes(search.toLowerCase()) &&
    (category === "All" || item.category === category)
  );

  return (
    <>
      <AppNavbar />

      <main className="equipment-page">
        <div className="equipment-header">
          <div>
            <h1>Browse Equipment</h1>
            <p>Find what you need for your next university project.</p>
          </div>

          <Link to="/equipment/create" className="equipment-primary-button">
            + List Equipment
          </Link>
        </div>

        <div className="equipment-filters">
          <input
            type="search"
            placeholder="Search equipment..."
            value={search}
            onChange={e => setSearch(e.target.value)}
          />

          <select
            value={category}
            onChange={e => setCategory(e.target.value)}
          >
            {categories.map(cat => (
              <option key={cat} value={cat}>{cat}</option>
            ))}
          </select>
        </div>

        <p>{filteredEquipment.length} equipment listings found</p>

        <div className="equipment-grid">
          {filteredEquipment.map(item => (
            <EquipmentCard
              key={item.equipmentId}
              equipment={item}
            />
          ))}
        </div>

        {filteredEquipment.length === 0 && (
          <p>No equipment found.</p>
        )}
      </main>
    </>
  );
}
