export interface EarnedBadge {
  badgeId: number;
  code: string;
  nameAr: string;
  descriptionAr: string;
  iconEmoji: string;
  earnedAt: string;
}

export interface LockedBadge {
  badgeId: number;
  code: string;
  nameAr: string;
  descriptionAr: string;
  iconEmoji: string;
  currentValue: number;
  threshold: number;
}

export interface MyGamificationSummary {
  totalPoints: number;
  rankInGrade: number;
  gradeId: number;
  gradeName: string;
  earnedBadges: EarnedBadge[];
  lockedBadges: LockedBadge[];
}

export interface LeaderboardEntry {
  rank: number;
  studentId: number;
  studentName: string;
  profileImageUrl: string | null;
  totalPoints: number;
  badgeCount: number;
  isCurrentUser: boolean;
}

export interface Leaderboard {
  topStudents: LeaderboardEntry[];
  myEntry: LeaderboardEntry | null;
}

export type PointReason =
  | "LessonCompleted"
  | "ExamPassed"
  | "PerfectExamScore"
  | "AssignmentSubmittedOnTime"
  | "AttendancePresent"
  | "CourseCompleted";

export interface PointsHistoryItem {
  points: number;
  reason: PointReason;
  reasonLabelAr: string;
  createdAt: string;
}

export interface PointsHistory {
  totalCount: number;
  items: PointsHistoryItem[];
}

export interface Badge {
  id: number;
  code: string;
  nameAr: string;
  descriptionAr: string;
  iconEmoji: string;
  criteriaType: string;
  threshold: number;
}
