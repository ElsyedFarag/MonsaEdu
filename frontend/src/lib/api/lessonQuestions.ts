import { apiClient } from "./client";
import type { LessonQuestionSortBy, LessonQuestionsResult, ToggleUpvoteResult } from "../../types/lessonQuestion";

export async function fetchLessonQuestions(
  lessonId: number,
  options?: { sortBy?: LessonQuestionSortBy; page?: number; pageSize?: number },
) {
  const { data } = await apiClient.get<LessonQuestionsResult>(`/lessonquestions/lesson/${lessonId}`, {
    params: { sortBy: options?.sortBy ?? "Newest", page: options?.page ?? 1, pageSize: options?.pageSize ?? 10 },
  });
  return data;
}

export async function askLessonQuestion(lessonId: number, body: string) {
  const { data } = await apiClient.post<number>(`/lessonquestions/lesson/${lessonId}`, { body });
  return data;
}

export async function replyToLessonQuestion(questionId: number, body: string) {
  const { data } = await apiClient.post<number>(`/lessonquestions/${questionId}/replies`, { body });
  return data;
}

export async function resolveLessonQuestion(questionId: number, isResolved: boolean) {
  await apiClient.put(`/lessonquestions/${questionId}/resolve`, { isResolved });
}

export async function deleteLessonQuestion(questionId: number) {
  await apiClient.delete(`/lessonquestions/${questionId}`);
}

export async function deleteLessonQuestionReply(replyId: number) {
  await apiClient.delete(`/lessonquestions/replies/${replyId}`);
}

export async function toggleQuestionUpvote(questionId: number) {
  const { data } = await apiClient.post<ToggleUpvoteResult>(`/lessonquestions/${questionId}/upvote`);
  return data;
}

export async function toggleReplyUpvote(replyId: number) {
  const { data } = await apiClient.post<ToggleUpvoteResult>(`/lessonquestions/replies/${replyId}/upvote`);
  return data;
}
