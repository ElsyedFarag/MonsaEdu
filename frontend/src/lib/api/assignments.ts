import { apiClient } from "./client";
import type { AssignmentSubmissionItem, CourseAssignment, CreateAssignmentPayload, MySubmission } from "../../types/assignment";

export async function fetchCourseAssignments(courseId: number) {
  const { data } = await apiClient.get<CourseAssignment[]>(`/assignments/course/${courseId}`);
  return data;
}

export async function createAssignment(payload: CreateAssignmentPayload) {
  const { courseId, ...body } = payload;
  const { data } = await apiClient.post<number>("/assignments", { courseId, ...body });
  return data;
}

export async function fetchAssignmentSubmissions(assignmentId: number) {
  const { data } = await apiClient.get<AssignmentSubmissionItem[]>(`/assignments/${assignmentId}/submissions`);
  return data;
}

export async function gradeAssignmentSubmission(submissionId: number, marks: number, teacherFeedback?: string) {
  await apiClient.put(`/assignments/submissions/${submissionId}/grade`, { marks, teacherFeedback });
}

export async function submitAssignment(assignmentId: number, fileUrl?: string, answerText?: string) {
  const { data } = await apiClient.post<number>("/assignments/submit", { assignmentId, fileUrl, answerText });
  return data;
}

export async function fetchMySubmission(assignmentId: number) {
  const { data } = await apiClient.get<MySubmission | null>(`/assignments/${assignmentId}/my-submission`);
  return data;
}
