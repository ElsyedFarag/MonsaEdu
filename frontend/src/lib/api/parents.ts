import { apiClient } from "./client";
import type { LinkedStudent } from "../../types/parent";

export async function fetchMyStudents() {
  const { data } = await apiClient.get<LinkedStudent[]>("/parents/my-students");
  return data;
}

export async function requestStudentLink(studentPhone: string) {
  const { data } = await apiClient.post<number>("/parents/link-requests", { studentPhone });
  return data;
}
