export interface TeacherCourse {
  id: number;
  title: string;
  price: number;
  coverImageUrl: string | null;
  subjectName: string;
  gradeName: string;
  isPublished: boolean;
  lessonsCount: number;
}

export interface CreateCoursePayload {
  subjectId: number;
  gradeId: number;
  title: string;
  description?: string;
  coverImageUrl?: string;
  price: number;
  semester?: string;
}

export type UpdateCoursePayload = CreateCoursePayload;

export interface LessonInput {
  courseId: number;
  title: string;
  videoUrl?: string;
  durationSeconds?: number;
  orderIndex: number;
  isFreePreview: boolean;
}

export interface UpdateLessonPayload {
  title: string;
  videoUrl?: string;
  durationSeconds?: number;
  orderIndex: number;
  isFreePreview: boolean;
}

export interface PendingExamGrading {
  examId: number;
  examTitle: string;
  courseTitle: string;
  pendingAttemptsCount: number;
}

export interface PendingAssignmentGrading {
  assignmentId: number;
  assignmentTitle: string;
  courseTitle: string;
  pendingSubmissionsCount: number;
}

export interface CourseUnansweredQuestions {
  courseId: number;
  courseTitle: string;
  unansweredCount: number;
}

export interface TeacherActionItems {
  totalPendingExamAttempts: number;
  totalPendingAssignmentSubmissions: number;
  totalUnansweredQuestions: number;
  examsNeedingGrading: PendingExamGrading[];
  assignmentsNeedingGrading: PendingAssignmentGrading[];
  coursesWithUnansweredQuestions: CourseUnansweredQuestions[];
}
