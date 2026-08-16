export interface TopCourse {
  courseId: number;
  title: string;
  teacherName: string;
  subscriptionsCount: number;
}

export interface RevenueDayPoint {
  date: string;
  amount: number;
}

export interface DashboardStats {
  totalStudents: number;
  totalTeachers: number;
  pendingTeacherApprovals: number;
  totalCourses: number;
  publishedCourses: number;
  revenueThisMonth: number;
  activeSubscriptions: number;
  pendingWithdrawRequests: number;
  pendingParentLinks: number;
  passRate: number | null;
  attendanceRate: number | null;
  topCourses: TopCourse[];
  revenueByDay: RevenueDayPoint[];
}

export interface AdminUser {
  id: number;
  fullName: string;
  email: string | null;
  phone: string | null;
  isActive: boolean;
  roles: string[];
  createdAt: string;
}

export interface PendingTeacher {
  teacherId: number;
  fullName: string;
  email: string | null;
  phone: string | null;
  bio: string | null;
  registeredAt: string;
}

export interface PendingParentLink {
  linkId: number;
  parentName: string;
  studentName: string;
  requestedAt: string;
}

export interface AuditLogItem {
  id: number;
  userId: number | null;
  action: string;
  entityName: string | null;
  entityId: number | null;
  createdAt: string;
}

// استخدام وتكلفة ميزات الذكاء الاصطناعي المتقدمة (بند 3.14) - راجع GetAiUsageSummaryQuery
// بالباك إند عن حدود دقة التكلفة التقديرية (مش تتبّع Tokens فعلي)
export interface AiUsageFeatureSummary {
  featureKey: string;
  successfulCalls: number;
  failedOrUnavailableCalls: number;
  estimatedCostUsd: number;
}

export interface AiUsageSummary {
  fromDate: string;
  toDate: string;
  totalSuccessfulCalls: number;
  totalFailedOrUnavailableCalls: number;
  totalEstimatedCostUsd: number;
  byFeature: AiUsageFeatureSummary[];
}

export interface CourseForReview {
  id: number;
  title: string;
  teacherName: string;
  subjectName: string;
  gradeName: string;
  price: number;
  lessonsCount: number;
  isPublished: boolean;
  createdAt: string;
}
