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

export async function confirmHandover(requestId) {
  const response = await api.post(`/v1/borrowing-requests/${requestId}/handover/confirm`);
  return response.data;
}

export async function confirmReturn(requestId) {
  const response = await api.post(`/v1/borrowing-requests/${requestId}/return/confirm`);
  return response.data;
}

export async function openBorrowingDispute(requestId, reason) {
  const response = await api.post(`/v1/borrowing-requests/${requestId}/dispute`, {
    reason,
  });
  return response.data;
}

export async function getAdminDisputes() {
  const response = await api.get("/admin/disputes");
  return response.data;
}

export async function resolveAdminDispute(requestId, resolutionNote, finalizeReturn = true) {
  const response = await api.post(`/admin/disputes/${requestId}/resolve`, {
    resolutionNote,
    finalizeReturn,
  });
  return response.data;
}

export async function finalizeAdminDispute(requestId) {
  const response = await api.post(`/admin/disputes/${requestId}/finalize`);
  return response.data;
}
