import api from "./api";

export async function getEquipment(params = {}) {
  const response = await api.get("/v1/equipment", { params });
  return response.data;
}

export async function getEquipmentById(id) {
  const response = await api.get(`/v1/equipment/${id}`);
  return response.data;
}

export async function createEquipment(equipment) {
  const response = await api.post("/v1/equipment", equipment);
  return response.data;
}

export async function getCategories() {
  const response = await api.get("/v1/categories");
  return response.data;
}

export async function getMyEquipment() {
  const response = await api.get("/v1/equipment/mine");
  return response.data;
}

export async function updateEquipment(id, equipment) {
  const response = await api.put(`/v1/equipment/${id}`, equipment);
  return response.data;
}

export async function removeEquipment(id) {
  await api.delete(`/v1/equipment/${id}`);
}
