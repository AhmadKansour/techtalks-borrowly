import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";
import api, { getStoredSession } from "./api";

function resolveHubUrl() {
  const configured = import.meta.env.VITE_API_BASE_URL?.trim();
  if (!configured) {
    return "/hubs/chat";
  }

  const base = configured.replace(/\/api\/?$/i, "").replace(/\/+$/, "");
  return `${base}/hubs/chat`;
}

export function createChatConnection() {
  return new HubConnectionBuilder()
    .withUrl(resolveHubUrl(), {
      accessTokenFactory: () => getStoredSession()?.accessToken ?? "",
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();
}

export async function getBorrowingChat(requestId) {
  const response = await api.get(`/v1/borrowing-requests/${requestId}/chat`);
  return response.data;
}

export async function sendBorrowingChatMessage(requestId, content) {
  const response = await api.post(`/v1/borrowing-requests/${requestId}/chat/messages`, {
    content,
  });
  return response.data;
}

export async function requestChatAdminReview(requestId, reason) {
  const response = await api.post(`/v1/borrowing-requests/${requestId}/chat/report`, {
    reason,
  });
  return response.data;
}

export async function getAdminFlaggedChats() {
  const response = await api.get("/admin/chats");
  return response.data;
}

export async function getAdminFlaggedChat(requestId) {
  const response = await api.get(`/admin/chats/${requestId}`);
  return response.data;
}

export async function blockAdminChat(requestId, reason) {
  const response = await api.post(`/admin/chats/${requestId}/block`, {
    reason,
  });
  return response.data;
}

export async function deleteAdminChat(requestId) {
  await api.delete(`/admin/chats/${requestId}`);
}
