import api from "./api";

export async function getNotifications({ unreadOnly = false, limit = 50 } = {}) {
  const response = await api.get("/v1/notifications", {
    params: { unreadOnly, limit },
  });
  return response.data;
}

export async function getUnreadNotificationCount() {
  const response = await api.get("/v1/notifications/unread-count");
  return response.data?.unreadCount ?? 0;
}

export async function getNotificationRecipients(search = "") {
  const params = search.trim() ? { search: search.trim() } : {};
  const response = await api.get("/v1/notifications/recipients", { params });
  return response.data;
}

export async function sendNotification(payload) {
  const response = await api.post("/v1/notifications", payload);
  return response.data;
}

export async function broadcastNotification(payload) {
  const response = await api.post("/v1/notifications/broadcast", payload);
  return response.data;
}

export async function markNotificationAsRead(notificationId) {
  const response = await api.post(`/v1/notifications/${notificationId}/read`);
  return response.data;
}

export async function markAllNotificationsAsRead() {
  const response = await api.post("/v1/notifications/read-all");
  return response.data;
}
