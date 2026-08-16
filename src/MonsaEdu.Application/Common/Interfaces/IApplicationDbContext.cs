using Microsoft.EntityFrameworkCore;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Common.Interfaces;

// الواجهة دي بتعزل طبقة Application عن EF Core الموجود في Infrastructure
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions {  get; }
    DbSet <Teacher> Teachers { get; }
    DbSet<Student> Students { get; }
    DbSet<Parent> Parents { get; }
    DbSet<ParentStudentLink> ParentStudentLinks { get; }
    DbSet<OtpCode> OtpCodes { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Governorate> Governorates { get; }
    DbSet<Center> Centers { get; }
    DbSet<Grade> Grades { get; }
    DbSet<Subject> Subjects { get; }
    DbSet<Course> Courses { get; }
    DbSet<WishlistItem> WishlistItems { get; }
    DbSet<Lesson> Lessons { get; }
    DbSet<LessonFile> LessonFiles { get; }
    DbSet<LessonQuestion> LessonQuestions { get; }
    DbSet<LessonQuestionReply> LessonQuestionReplies { get; }
    DbSet<LessonQuestionUpvote> LessonQuestionUpvotes { get; }
    DbSet<LessonQuestionReplyUpvote> LessonQuestionReplyUpvotes { get; }
    DbSet<LiveSession> LiveSessions { get; }
    DbSet<LiveSessionAttendance> LiveSessionAttendances { get; }
    DbSet<SubscriptionPlan> SubscriptionPlans { get; }
    DbSet<Coupon> Coupons { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<Subscription> Subscriptions { get; }
    DbSet<WithdrawRequest> WithdrawRequests { get; }
    DbSet<QuestionBank> QuestionBank { get; }
    DbSet<QuestionChoice> QuestionChoices { get; }
    DbSet<Exam> Exams { get; }
    DbSet<ExamAttempt> ExamAttempts { get; }
    DbSet<ExamAnswer> ExamAnswers { get; }
    DbSet<Assignment> Assignments { get; }
    DbSet<AssignmentSubmission> AssignmentSubmissions { get; }
    DbSet<Attendance> Attendances { get; }
    DbSet<Certificate> Certificates { get; }
    DbSet<LessonProgress> LessonProgresses { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<NotificationPreference> NotificationPreferences { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<Message> Messages { get; }
    DbSet<Review> Reviews { get; }
    DbSet<SystemSetting> SystemSettings { get; }
    DbSet<PaymentMethodSetting> PaymentMethodSettings { get; }
    DbSet<Advertisement> Advertisements { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<AiUsageLog> AiUsageLogs { get; }
    DbSet<Referral> Referrals { get; }
    DbSet<PointTransaction> PointTransactions { get; }
    DbSet<Badge> Badges { get; }
    DbSet<StudentBadge> StudentBadges { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
