namespace MonsaEdu.Domain.Enums;

public enum QuestionType { MCQ, TrueFalse, Fill, Order, Essay, ImageUpload }
public enum DifficultyLevel { Easy, Medium, Hard }
public enum ExamAttemptStatus { InProgress, Submitted, Graded }
public enum SubmissionStatus { Submitted, Late, Graded }
public enum PaymentMethod { Card, Wallet, VodafoneCash, BankTransfer }
public enum PaymentStatus { Pending, Success, Failed, Refunded }
public enum SubscriptionStatus { Active, Expired, Cancelled }
public enum LiveSessionStatus { Scheduled, Live, Ended, Cancelled }
public enum NotificationChannel { Email, SMS, Push, WhatsApp, InApp }
public enum DiscountType { Percentage, Fixed }
public enum LinkStatus { Pending, Approved, Rejected }
public enum WithdrawStatus { Pending, Approved, Rejected, Paid }
public enum AttendanceStatus { Present, Absent, Late }
public enum AuthProviderType { Local, Google, Facebook }

// حالة سجل الإحالة: Pending لحد ما المُحال يعمل أول عملية دفع ناجحة (Rewarded)،
// أو Cancelled لو اتعكست المكافأة (راجع RefundPaymentCommand - استرجاع أول دفعة بعد ما كوفئ عليها)
public enum ReferralStatus { Pending, Rewarded, Cancelled }

// نظام التحفيز (Gamification): سبب منح النقاط - كل سبب مرتبط بحدث محدد في النظام (راجع
// IGamificationService/GamificationService)، وبيتسجل مع (StudentId + ReferenceType + ReferenceId)
// عشان نمنع منح نفس النقاط مرتين لنفس الحدث بالظبط (مثلاً نفس الدرس أو نفس محاولة الامتحان)
public enum PointReason
{
    LessonCompleted,
    ExamPassed,
    PerfectExamScore,
    AssignmentSubmittedOnTime,
    AttendancePresent,
    CourseCompleted
}

// نوع معيار استحقاق الشارة - PointsThreshold بيقارن بإجمالي نقاط الطالب (Student.TotalPoints)،
// وباقي الأنواع بتقارن بعدد مرات منح نقاط بسبب معيّن (راجع GamificationService.GetCriteriaValueAsync -
// عدد PointTransactions بسبب معيّن هو نفسه عدد مرات تحقق الحدث ده، بفضل قاعدة "نقطة واحدة لكل حدث" أعلاه)
public enum BadgeCriteriaType
{
    PointsThreshold,
    LessonsCompletedCount,
    ExamsPassedCount,
    PerfectExamScoreCount,
    AttendancePresentCount,
    CoursesCompletedCount,
    AssignmentsOnTimeCount
}
