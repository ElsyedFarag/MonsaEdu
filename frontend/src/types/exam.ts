export type QuestionType = "MCQ" | "TrueFalse" | "Fill" | "Order" | "Essay" | "ImageUpload";

export interface CourseExam {
  examId: number;
  title: string;
  durationMinutes: number;
  totalMarks: number | null;
  startDate: string | null;
  endDate: string | null;
  myAttemptId: number | null;
  myAttemptStatus: "InProgress" | "Submitted" | "Graded" | null;
  myScore: number | null;
}

export interface ExamChoice {
  id: number;
  choiceText: string;
}

export interface ExamQuestionForStudent {
  questionId: number;
  questionText: string;
  questionType: QuestionType;
  marks: number;
  choices: ExamChoice[] | null;
}

export interface StartExamAttemptResult {
  attemptId: number;
  durationMinutes: number;
  startedAt: string;
  /** الوقت المتبقي الفعلي بالثواني (بيحسبه السيرفر بناءً على وقت بداية المحاولة الحقيقي -
   * مهم عند استئناف محاولة شغالة بالفعل بعد Refresh، عشان الطالب ميكسبش وقت إضافي مجانًا) */
  remainingSeconds: number;
  questions: ExamQuestionForStudent[];
}

export interface AnswerInput {
  questionId: number;
  selectedChoiceId?: number | null;
  answerText?: string | null;
  uploadedFileUrl?: string | null;
  /** خاص بسؤال الترتيب (Order) بس - معرّفات الـ choices بالترتيب اللي رتّبه الطالب */
  orderedChoiceIds?: number[] | null;
}

export interface SubmitExamAttemptResult {
  totalScore: number;
  maxPossibleScore: number;
  fullyGraded: boolean;
}

export interface QuestionChoiceInput {
  choiceText: string;
  isCorrect: boolean;
}

export interface QuestionChoiceItem {
  id: number;
  choiceText: string;
  isCorrect: boolean;
}

export interface QuestionBankItem {
  id: number;
  questionText: string;
  questionType: QuestionType;
  marks: number;
  difficulty: "Easy" | "Medium" | "Hard";
  choices: QuestionChoiceItem[];
  isUsedInExam: boolean;
}

export interface CreateQuestionPayload {
  subjectId: number;
  questionText: string;
  questionType: QuestionType;
  marks: number;
  difficulty: "Easy" | "Medium" | "Hard";
  choices?: QuestionChoiceInput[];
}

export interface ExamQuestionInput {
  questionId: number;
  marks: number;
}

export interface CreateExamPayload {
  courseId: number;
  title: string;
  durationMinutes: number;
  shuffleQuestions: boolean;
  showResultImmediately: boolean;
  startDate?: string;
  endDate?: string;
  questions: ExamQuestionInput[];
  // نسبة النجاح (1-100) - اختياري، لو مش محدد الباك اند بيستخدم 50% كافتراضي في تقارير الإدارة
  passingPercentage?: number;
}

export interface AnswerResult {
  answerId: number;
  questionId: number;
  questionText: string;
  answerText: string | null;
  uploadedFileUrl: string | null;
  obtainedMarks: number | null;
  marks: number;
  isCorrect: boolean | null;
  teacherFeedback: string | null;
}

export interface AttemptForGrading {
  attemptId: number;
  studentName: string;
  submittedAt: string;
  pendingAnswersCount: number;
  tabSwitchCount: number;
}

export interface ExamAttemptResult {
  attemptId: number;
  examTitle: string;
  totalScore: number | null;
  maxScore: number;
  status: string;
  tabSwitchCount: number;
  answers: AnswerResult[];
}

// ===== توليد أسئلة بالذكاء الاصطناعي من محتوى الدرس (بند 3.14 في وثيقة المتطلبات) =====

export interface GeneratedQuestionChoice {
  choiceText: string;
  isCorrect: boolean;
}

export interface GeneratedQuestion {
  questionText: string;
  questionType: QuestionType;
  marks: number;
  difficulty: "Easy" | "Medium" | "Hard";
  choices: GeneratedQuestionChoice[];
}

export interface GenerateExamQuestionsPayload {
  questionCount: number;
  questionType: "MCQ" | "TrueFalse";
  difficulty: "Easy" | "Medium" | "Hard";
  extraInstructions?: string;
}

export interface GenerateExamQuestionsResponse {
  isAvailable: boolean;
  subjectId: number;
  questions: GeneratedQuestion[];
}
