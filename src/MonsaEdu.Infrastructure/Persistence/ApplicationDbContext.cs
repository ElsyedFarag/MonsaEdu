using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Parent> Parents => Set<Parent>();
    public DbSet<ParentStudentLink> ParentStudentLinks => Set<ParentStudentLink>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Governorate> Governorates => Set<Governorate>();
    public DbSet<Center> Centers => Set<Center>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonFile> LessonFiles => Set<LessonFile>();
    public DbSet<LessonQuestion> LessonQuestions => Set<LessonQuestion>();
    public DbSet<LessonQuestionReply> LessonQuestionReplies => Set<LessonQuestionReply>();
    public DbSet<LessonQuestionUpvote> LessonQuestionUpvotes => Set<LessonQuestionUpvote>();
    public DbSet<LessonQuestionReplyUpvote> LessonQuestionReplyUpvotes => Set<LessonQuestionReplyUpvote>();
    public DbSet<LiveSession> LiveSessions => Set<LiveSession>();
    public DbSet<LiveSessionAttendance> LiveSessionAttendances => Set<LiveSessionAttendance>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<WithdrawRequest> WithdrawRequests => Set<WithdrawRequest>();
    public DbSet<QuestionBank> QuestionBank => Set<QuestionBank>();
    public DbSet<QuestionChoice> QuestionChoices => Set<QuestionChoice>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();
    public DbSet<ExamAnswer> ExamAnswers => Set<ExamAnswer>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<PaymentMethodSetting> PaymentMethodSettings => Set<PaymentMethodSetting>();
    public DbSet<Advertisement> Advertisements => Set<Advertisement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AiUsageLog> AiUsageLogs => Set<AiUsageLog>();
    public DbSet<Referral> Referrals => Set<Referral>();
    public DbSet<PointTransaction> PointTransactions => Set<PointTransaction>();
    public DbSet<Badge> Badges => Set<Badge>();
    public DbSet<StudentBadge> StudentBadges => Set<StudentBadge>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // بيطبق كل كلاسات الـ Configuration الموجودة في مجلد Persistence/Configurations تلقائيًا
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // حذف ناعم (Soft Delete) - راجع تعريف ISoftDeletable في BaseEntity.cs للكيانات المشمولة وليه.
        // أي كيان بينفّذ الواجهة دي بيتفلتر تلقائيًا من كل استعلام عادي لو IsDeleted=true - مش
        // محتاجين نكتب ".Where(x => !x.IsDeleted)" يدوي في كل Query.
        // ملحوظة: الفلتر ده مش بيتوارث تلقائيًا للعلاقات (زي Course.Lessons) - لو حذفت مادة
        // ناعمًا، دروسها هتفضل ظاهرة في استعلام مباشر عليها إلا لو اتحذفت هي كمان صراحةً؛
        // مفيش Cascade تلقائي للحذف الناعم زي اللي بيحصل مع الحذف الفعلي في قاعدة البيانات
        // (راجع DeleteCourseCommand مثال على تعويض ده يدويًا)
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (!typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType)) continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var isDeletedProperty = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
            var notDeleted = Expression.Equal(isDeletedProperty, Expression.Constant(false));
            builder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(notDeleted, parameter));
        }
    }

    // بيحوّل أي "حذف" (_db.Xxx.Remove(entity)) لكيان بينفّذ ISoftDeletable لتحديث IsDeleted=true
    // بدل حذف فعلي (DELETE) - بشكل شفاف تمامًا من غير ما نغيّر أي كود في الـ Handlers نفسها
    // (اللي فضلت بتنادي .Remove() عادي زي ما هي). كيانات تانية زي RefreshToken/OtpCode
    // (اللي معملتش الواجهة دي) بتتحذف فعليًا زي ما كانت بالظبط - راجع ISoftDeletable للتفاصيل
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<ISoftDeletable>())
        {
            if (entry.State != EntityState.Deleted) continue;
            entry.State = EntityState.Modified;
            entry.Entity.IsDeleted = true;
            entry.Entity.DeletedAt = DateTime.UtcNow;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
