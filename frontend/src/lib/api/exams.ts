import { apiClient } from "./client";
import type {
  AnswerInput,
  AttemptForGrading,
  CourseExam,
  CreateExamPayload,
  CreateQuestionPayload,
  ExamAttemptResult,
  GenerateExamQuestionsPayload,
  GenerateExamQuestionsResponse,
  GeneratedQuestion,
  QuestionBankItem,
  QuestionChoiceInput,
  QuestionType,
  StartExamAttemptResult,
  SubmitExamAttemptResult,
} from "../../types/exam";

export async function fetchAttemptsForGrading(examId: number) {
  const { data } = await apiClient.get<AttemptForGrading[]>(`/exams/${examId}/attempts-for-grading`);
  return data;
}

export async function gradeEssayAnswer(answerId: number, obtainedMarks: number, teacherFeedback?: string) {
  await apiClient.put(`/exams/answers/${answerId}/grade`, { obtainedMarks, teacherFeedback });
}

export async function fetchQuestionBank(subjectId?: number, type?: QuestionType) {
  const { data } = await apiClient.get<QuestionBankItem[]>("/exams/questions", { params: { subjectId, type } });
  return data;
}

export async function createQuestion(payload: CreateQuestionPayload) {
  const { data } = await apiClient.post<number>("/exams/questions", payload);
  return data;
}

export interface UpdateQuestionPayload {
  questionText: string;
  marks: number;
  difficulty: "Easy" | "Medium" | "Hard";
  choices?: QuestionChoiceInput[];
}

export async function updateQuestion(id: number, payload: UpdateQuestionPayload) {
  await apiClient.put(`/exams/questions/${id}`, payload);
}

export async function deleteQuestion(id: number) {
  await apiClient.delete(`/exams/questions/${id}`);
}

export async function createExam(payload: CreateExamPayload) {
  const { data } = await apiClient.post<number>("/exams", payload);
  return data;
}

export async function fetchCourseExams(courseId: number) {
  const { data } = await apiClient.get<CourseExam[]>(`/exams/course/${courseId}`);
  return data;
}

export async function startExamAttempt(examId: number) {
  const { data } = await apiClient.post<StartExamAttemptResult>(`/exams/${examId}/start`);
  return data;
}

export async function submitExamAttempt(attemptId: number, answers: AnswerInput[]) {
  const { data } = await apiClient.post<SubmitExamAttemptResult>(`/exams/attempts/${attemptId}/submit`, answers);
  return data;
}

// بتتبعت من صفحة أداء الامتحان كل مرة يرصد فيها الفرونت إن الطالب سايب تبويب/نافذة الامتحان
// وقت ما المحاولة لسه شغالة. مفيش داعي ننتظر رد النداء ده أو نعالج فشله بأي شكل خاص - لو
// فشل لأي سبب (مشكلة شبكة لحظية)، مش هيأثر على تجربة الطالب، وهيتسجل في المرة الجاية عادي
export async function recordExamViolation(attemptId: number) {
  const { data } = await apiClient.post<number>(`/exams/attempts/${attemptId}/violation`);
  return data;
}

export async function fetchExamAttemptResult(attemptId: number) {
  const { data } = await apiClient.get<ExamAttemptResult>(`/exams/attempts/${attemptId}/result`);
  return data;
}

// ===== توليد أسئلة بالذكاء الاصطناعي من محتوى الدرس (بند 3.14 في وثيقة المتطلبات) =====

export async function generateExamQuestions(lessonId: number, payload: GenerateExamQuestionsPayload) {
  const { data } = await apiClient.post<GenerateExamQuestionsResponse>(`/exams/lessons/${lessonId}/generate-questions`, payload);
  return data;
}

export async function saveGeneratedQuestions(subjectId: number, questions: GeneratedQuestion[]) {
  const { data } = await apiClient.post<number[]>("/exams/questions/save-generated", { subjectId, questions });
  return data;
}
