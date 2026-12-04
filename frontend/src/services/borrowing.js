import api from "./api";

export async function createBorrowingRequest({ equipmentId, durationDays }) {
  const response = await api.post("/v1/borrowing-requests", {
    equipmentId,
    durationDays,
  });
  return response.data;
}

export async function getOutgoingBorrowingRequests() {
  const response = await api.get("/v1/borrowing-requests/outgoing");
  return response.data;
}

export async function getIncomingBorrowingRequests() {
  const response = await api.get("/v1/borrowing-requests/incoming");
  return response.data;
}

export async function approveBorrowingRequest(requestId, approvedDurationDays) {
  const response = await api.post(`/v1/borrowing-requests/${requestId}/approve`, {
    approvedDurationDays,
  });
  return response.data;
}

export async function rejectBorrowingRequest(requestId) {
  const response = await api.post(`/v1/borrowing-requests/${requestId}/reject`);
  return response.data;
}

export async function cancelBorrowingRequest(requestId) {
  const response = await api.post(`/v1/borrowing-requests/${requestId}/cancel`);
  return response.data;
}
