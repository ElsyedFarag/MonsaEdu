import { apiClient } from "./client";
import type {
  CreateCoursePayload,
  LessonInput,
  TeacherActionItems,
  TeacherCourse,
  UpdateCoursePayload,
  UpdateLessonPayload,
} from "../../types/teacherCourse";
import type { LessonFile } from "../../types/course";

export interface LessonEditDetails {
  id: number;
  title: string;
  videoUrl: string | null;
  durationSeconds: number | null;
  orderIndex: number;
  isFreePreview: boolean;
  files: LessonFile[];
}

export async function fetchTeacherCourses() {
  const { data } = await apiClient.get<TeacherCourse[]>("/courses/teacher-mine");
  return data;
}

// ملخّص "محتاج فعل مني دلوقتي": امتحانات محتاجة تصحيح، تسليمات واجبات لسه Pending، وأسئلة
// طلاب لسه مردودش عليها - كل ده مجمّع في نفس الاستعلام على الباك اند (راجع
// GetTeacherActionItemsQueryHandler) بدل ما نلف على كل مادة/امتحان/درس من الفرونت إند
export async function fetchTeacherActionItems() {
  const { data } = await apiClient.get<TeacherActionItems>("/courses/teacher-mine/action-items");
  return data;
}

export async function createCourse(payload: CreateCoursePayload) {
  const { data } = await apiClient.post<number>("/courses", payload);
  return data;
}

export async function updateCourse(courseId: number, payload: UpdateCoursePayload) {
  await apiClient.put(`/courses/${courseId}`, payload);
}

export async function deleteCourse(courseId: number) {
  await apiClient.delete(`/courses/${courseId}`);
}

export async function createLesson(payload: LessonInput) {
  const { data } = await apiClient.post<number>("/lessons", payload);
  return data;
}

export async function updateLesson(lessonId: number, payload: UpdateLessonPayload) {
  await apiClient.put(`/lessons/${lessonId}`, payload);
}

export async function fetchLessonForEdit(lessonId: number) {
  const { data } = await apiClient.get<LessonEditDetails>(`/lessons/${lessonId}/edit`);
  return data;
}

export async function deleteLesson(lessonId: number) {
  await apiClient.delete(`/lessons/${lessonId}`);
}

export async function addLessonFile(lessonId: number, payload: { fileUrl: string; fileName?: string; fileType?: string }) {
  const { data } = await apiClient.post<number>(`/lessons/${lessonId}/files`, payload);
  return data;
}

export async function deleteLessonFile(fileId: number) {
  await apiClient.delete(`/lessons/files/${fileId}`);
}
