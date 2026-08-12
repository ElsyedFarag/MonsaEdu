export type SubscriptionStatus = "Active" | "Expired" | "Cancelled";

export interface MySubscription {
  courseId: number;
  title: string;
  coverImageUrl: string | null;
  teacherName: string;
  subjectName: string;
  endDate: string;
  status: SubscriptionStatus;
  totalLessons: number;
  completedLessons: number;
  completionPercentage: number;
  nextLessonId: number | null;
  nextLessonTitle: string | null;
}
