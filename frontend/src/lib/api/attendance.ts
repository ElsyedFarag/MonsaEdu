import { apiClient } from "./client";
import type { AttendanceRecord, AttendanceStatus, RosterEntry } from "../../types/attendance";

export async function fetchLiveSessionRoster(liveSessionId: number) {
  const { data } = await apiClient.get<RosterEntry[]>(`/attendance/live-session/${liveSessionId}/roster`);
  return data;
}

export async function markAttendance(liveSessionId: number, entries: { studentId: number; status: AttendanceStatus }[]) {
  await apiClient.post(`/attendance/live-session/${liveSessionId}`, { entries });
}

export async function fetchMyAttendance() {
  const { data } = await apiClient.get<AttendanceRecord[]>("/attendance/mine");
  return data;
}

export async function fetchChildAttendance(studentId: number) {
  const { data } = await apiClient.get<AttendanceRecord[]>(`/attendance/student/${studentId}`);
  return data;
}
