export type ProgressItemType = "Exam" | "Assignment";

export interface ProgressPoint {
  date: string;
  title: string;
  type: ProgressItemType;
  subjectId: number;
  subjectName: string;
  percentScore: number;
}

export interface WeakSubject {
  subjectId: number;
  subjectName: string;
  averagePercent: number;
  itemsCount: number;
}

export interface LearningAnalyticsSummary {
  overallAveragePercent: number | null;
  totalGradedItems: number;
  trendPercent: number | null;
}

export interface LearningAnalytics {
  summary: LearningAnalyticsSummary;
  progressOverTime: ProgressPoint[];
  weakSubjects: WeakSubject[];
}

export interface ClassProgressPoint {
  examId: number;
  examTitle: string;
  date: string;
  averagePercent: number;
  attemptsCount: number;
}

export interface WeakTopic {
  examId: number;
  examTitle: string;
  averagePercent: number;
  attemptsCount: number;
}

export interface StudentPerformance {
  studentId: number;
  studentName: string;
  averagePercent: number;
  itemsCount: number;
}

export interface CourseAnalytics {
  classProgressOverTime: ClassProgressPoint[];
  weakestTopics: WeakTopic[];
  studentBreakdown: StudentPerformance[];
}
