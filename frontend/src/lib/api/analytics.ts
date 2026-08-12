import { apiClient } from "./client";
import type { CourseAnalytics, LearningAnalytics } from "../../types/analytics";

export async function fetchMyLearningAnalytics() {
  const { data } = await apiClient.get<LearningAnalytics>("/analytics/my-progress");
  return data;
}

export async function fetchChildLearningAnalytics(studentId: number) {
  const { data } = await apiClient.get<LearningAnalytics>(`/analytics/students/${studentId}`);
  return data;
}

export async function fetchCourseAnalytics(courseId: number) {
  const { data } = await apiClient.get<CourseAnalytics>(`/analytics/courses/${courseId}`);
  return data;
}

export async function fetchCourseStudentAnalytics(courseId: number, studentId: number) {
  const { data } = await apiClient.get<LearningAnalytics>(`/analytics/courses/${courseId}/students/${studentId}`);
  return data;
}
