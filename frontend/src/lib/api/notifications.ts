import { apiClient } from "./client";
import type { NotificationItem, NotificationPreferences } from "../../types/notification";

export async function fetchMyNotifications(page = 1, pageSize = 20) {
  const { data } = await apiClient.get<NotificationItem[]>("/notifications/mine", { params: { page, pageSize } });
  return data;
}

export async function fetchUnreadCount() {
  const { data } = await apiClient.get<number>("/notifications/mine/unread-count");
  return data;
}

export async function markNotificationRead(id: number) {
  await apiClient.put(`/notifications/${id}/read`);
}

export async function markAllNotificationsRead() {
  const { data } = await apiClient.put<number>("/notifications/read-all");
  return data;
}

export async function fetchNotificationPreferences() {
  const { data } = await apiClient.get<NotificationPreferences>("/notifications/preferences");
  return data;
}

export async function updateNotificationPreferences(preferences: NotificationPreferences) {
  await apiClient.put("/notifications/preferences", preferences);
}
