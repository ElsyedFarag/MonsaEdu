export interface CourseAssignment {
  id: number;
  title: string;
  dueDate: string;
  maxMarks: number | null;
  submissionsCount: number;
}

export interface CreateAssignmentPayload {
  courseId: number;
  title: string;
  description?: string;
  dueDate: string;
  maxMarks?: number;
}

export type SubmissionStatus = "Submitted" | "Late" | "Graded";

export interface AssignmentSubmissionItem {
  submissionId: number;
  studentId: number;
  studentName: string;
  submittedAt: string;
  status: SubmissionStatus;
  marks: number | null;
  fileUrl: string | null;
}

export interface MySubmission {
  submissionId: number;
  submittedAt: string;
  status: SubmissionStatus;
  marks: number | null;
  teacherFeedback: string | null;
  fileUrl: string | null;
  answerText: string | null;
}
