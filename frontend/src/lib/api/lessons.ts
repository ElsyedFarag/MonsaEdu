import { apiClient } from "./client";
import type { CourseLessonForStudent, CourseProgress, LessonWatch } from "../../types/course";

export async function fetchCourseLessons(courseId: number) {
  const { data } = await apiClient.get<CourseLessonForStudent[]>(`/lessons/course/${courseId}`);
  return data;
}

export async function fetchLessonWatch(lessonId: number) {
  const { data } = await apiClient.get<LessonWatch>(`/lessons/${lessonId}/watch`);
  return data;
}

export async function fetchCourseProgress(courseId: number) {
  const { data } = await apiClient.get<CourseProgress>(`/lessons/course/${courseId}/progress`);
  return data;
}

// بتتنادى بشكل دوري وقت مشاهدة الفيديو (وبردو لما يدوس "تم الإكمال" يدويًا). مصمّمة عشان
// تتنادى كتير من غير ما توقف واجهة المستخدم - أي فشل (مثلًا لحظة انقطاع الإنترنت) بيتجاهله
// الكولر (راجع LessonWatchPage) لأنها مش عملية حرجة يستاهل يقاطع بيها تجربة المشاهدة
export async function updateLessonProgress(lessonId: number, positionSeconds: number, markCompleted = false) {
  await apiClient.put(`/lessons/${lessonId}/progress`, { positionSeconds, markCompleted });
}

// تلخيص الدرس بالذكاء الاصطناعي (بند 3.14 في وثيقة المتطلبات)
export interface LessonSummaryResponse {
  isAvailable: boolean;
  summaryAr: string | null;
  keyPointsAr: string[];
}

export async function summarizeLesson(lessonId: number) {
  const { data } = await apiClient.post<LessonSummaryResponse>(`/lessons/${lessonId}/summarize`);
  return data;
}
