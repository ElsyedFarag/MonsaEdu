import { apiClient } from "./client";
import type { CourseLiveSession, CreateLiveSessionPayload } from "../../types/liveSession";

export async function fetchCourseLiveSessions(courseId: number) {
  const { data } = await apiClient.get<CourseLiveSession[]>(`/livesessions/course/${courseId}`);
  return data;
}

export async function createLiveSession(payload: CreateLiveSessionPayload) {
  const { data } = await apiClient.post<number>("/livesessions", payload);
  return data;
}

export async function startLiveSession(id: number) {
  await apiClient.post(`/livesessions/${id}/start`);
}

export async function endLiveSession(id: number, recordingUrl?: string) {
  await apiClient.post(`/livesessions/${id}/end`, null, { params: { recordingUrl } });
}

export async function joinLiveSession(id: number) {
  const { data } = await apiClient.post<{ meetingUrl: string | null }>(`/livesessions/${id}/join`);
  return data;
}

export async function leaveLiveSession(id: number) {
  await apiClient.post(`/livesessions/${id}/leave`);
}
