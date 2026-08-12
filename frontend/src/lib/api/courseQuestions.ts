import { apiClient } from "./client";
import type { LessonQuestionSortBy, LessonQuestionsResult } from "../../types/lessonQuestion";

// نقاش عام على مستوى المادة كلها (مش مربوط بدرس معيّن) - الرد/الحذف/التصويت بيستخدموا نفس
// دوال lessonQuestions.ts لأنهم شغالين بمعرف السؤال/الرد بغض النظر عن نطاقه
export async function fetchCourseQuestions(
  courseId: number,
  options?: { sortBy?: LessonQuestionSortBy; page?: number; pageSize?: number },
) {
  const { data } = await apiClient.get<LessonQuestionsResult>(`/coursequestions/course/${courseId}`, {
    params: { sortBy: options?.sortBy ?? "Newest", page: options?.page ?? 1, pageSize: options?.pageSize ?? 10 },
  });
  return data;
}

export async function askCourseQuestion(courseId: number, body: string) {
  const { data } = await apiClient.post<number>(`/coursequestions/course/${courseId}`, { body });
  return data;
}
