import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import AppNavbar from "../components/AppNavbar";
import EquipmentCard from "../components/EquipmentCard";
import {
  getEquipment,
  getCategories,
  getMyEquipment
} from "../services/equipment";
import { extractApiError } from "../services/api";

export default function EquipmentBrowse() {
  const [search, setSearch] = useState("");
  const [category, setCategory] = useState("");
  const [categories, setCategories] = useState([]);
  const [equipment, setEquipment] = useState([]);
  const [mine, setMine] = useState(false);
  const [page, setPage] = useState(1);
  const [pagination, setPagination] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [categoryError, setCategoryError] = useState("");

  useEffect(() => {
    let active = true;

    getCategories()
      .then(data => {
        if (active) setCategories(data);
      })
      .catch(err => {
        if (active) setCategoryError(extractApiError(err).message);
      });

    return () => { active = false; };
  }, []);

  useEffect(() => {
    let active = true;

    const timer = setTimeout(async () => {
      if (!active) return;

      setLoading(true);
      setError("");

      try {
        if (mine) {
          const data = await getMyEquipment();

          if (active) {
            setEquipment(data);
            setPagination(null);
          }
        } else {
          const params = { page, pageSize: 10 };

          if (search.trim()) params.search = search.trim();
          if (category) params.categoryId = Number(category);

          const data = await getEquipment(params);

          if (active) {
            setEquipment(data.items);
            setPagination(data);
          }
        }
      } catch (err) {
        if (active) {
          setEquipment([]);
          setPagination(null);
          setError(extractApiError(err).message);
        }
      } finally {
        if (active) setLoading(false);
      }
    }, 300);

    return () => {
      active = false;
      clearTimeout(timer);
    };
  }, [search, category, page, mine]);

  function changeView(showMine) {
    setLoading(true);
    setMine(showMine);
    setSearch("");
    setCategory("");
    setPage(1);
  }

  return (
    <>
      <AppNavbar />

      <main className="equipment-page">
        <div className="equipment-header">
          <div>
            <h1>{mine ? "My Listings" : "Browse Equipment"}</h1>
            <p>
              {mine
                ? "View the equipment you have listed."
                : "Find what you need for your next university project."}
            </p>
          </div>

          <Link to="/equipment/create" className="equipment-primary-button">
            + List Equipment
          </Link>
        </div>

        <div className="equipment-filters">
          <button
            className={mine ? "equipment-secondary-button" : "equipment-primary-button"}
            onClick={() => changeView(false)}
            disabled={!mine}
          >
            Browse Equipment
          </button>

          <button
            className={mine ? "equipment-primary-button" : "equipment-secondary-button"}
            onClick={() => changeView(true)}
            disabled={mine}
          >
            My Listings
          </button>
        </div>

        {!mine && (
          <div className="equipment-filters">
            <input
              type="search"
              aria-label="Search equipment"
              placeholder="Search equipment..."
              value={search}
              maxLength={120}
              onChange={e => {
                setSearch(e.target.value);
                setPage(1);
                setLoading(true);
              }}
            />

            <select
              aria-label="Filter by category"
              value={category}
              onChange={e => {
                setCategory(e.target.value);
                setPage(1);
                setLoading(true);
              }}
            >
              <option value="">All categories</option>
              {categories.map(cat => (
                <option key={cat.categoryId} value={cat.categoryId}>
                  {cat.name}
                </option>
              ))}
            </select>
          </div>
        )}

        {!mine && categoryError && (
          <p role="alert" className="equipment-error">{categoryError}</p>
        )}

        {loading ? (
          <p>Loading equipment...</p>
        ) : error ? (
          <p role="alert" className="equipment-error">{error}</p>
        ) : (
          <>
            <p>{pagination?.totalCount ?? equipment.length} equipment {(pagination?.totalCount ?? equipment.length) === 1 ? "listing" : "listings"} found</p>

            <div className="equipment-grid">
              {equipment.map(item => (
                <EquipmentCard
                  key={item.equipmentId}
                  equipment={item}
                />
              ))}
            </div>

            {equipment.length === 0 && <p>No equipment found.</p>}

            {!mine && pagination && pagination.totalPages > 1 && (
              <div className="equipment-pagination">
                <button
                  className="equipment-secondary-button"
                  disabled={!pagination.hasPreviousPage}
                  onClick={() => {
                    setPage(p => p - 1);
                    setLoading(true);
                  }}
                >
                  Previous
                </button>

                <span>
                  Page {pagination.page} of {Math.max(1, pagination.totalPages)}
                </span>

                <button
                  className="equipment-secondary-button"
                  disabled={!pagination.hasNextPage}
                  onClick={() => {
                    setPage(p => p + 1);
                    setLoading(true);
                  }}
                >
                  Next
                </button>
              </div>
            )}
          </>
        )}
      </main>
    </>
  );
}
