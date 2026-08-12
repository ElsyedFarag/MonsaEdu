import { apiClient } from "./client";
import type { CourseReviews, MyReview, TeacherReviews } from "../../types/review";

export async function fetchCourseReviews(courseId: number, page = 1, pageSize = 10) {
  const { data } = await apiClient.get<CourseReviews>(`/reviews/course/${courseId}`, { params: { page, pageSize } });
  return data;
}

export async function fetchTeacherReviews(teacherId: number, page = 1, pageSize = 10) {
  const { data } = await apiClient.get<TeacherReviews>(`/reviews/teacher/${teacherId}`, { params: { page, pageSize } });
  return data;
}

export async function fetchMyTeacherReviews(page = 1, pageSize = 10) {
  const { data } = await apiClient.get<TeacherReviews>("/reviews/mine", { params: { page, pageSize } });
  return data;
}

export async function fetchMyReview(courseId: number) {
  const { data } = await apiClient.get<MyReview | null>(`/reviews/course/${courseId}/mine`);
  return data;
}

export async function submitReview(courseId: number, rating: number, comment: string | null) {
  const { data } = await apiClient.put<number>(`/reviews/course/${courseId}`, { rating, comment });
  return data;
}

export async function deleteMyReview(courseId: number) {
  await apiClient.delete(`/reviews/course/${courseId}/mine`);
}

export async function deleteReview(reviewId: number) {
  await apiClient.delete(`/reviews/${reviewId}`);
}
