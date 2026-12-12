import { HubConnectionBuilder, LogLevel } from "@microsoft/signalr";
import { getStoredSession } from "./api";

export function createNotificationConnection() {
  const configured = import.meta.env.VITE_API_BASE_URL?.trim();
  const base = configured
    ? configured.replace(/\/api\/?$/i, "").replace(/\/+$/, "")
    : "";

  return new HubConnectionBuilder()
    .withUrl(`${base}/hubs/notifications`, {
      accessTokenFactory: () => getStoredSession()?.accessToken ?? "",
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build();
}
