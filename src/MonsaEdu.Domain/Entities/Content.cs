using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

public class Subject : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public string Name { get; set; } = null!;
    public int GradeId { get; set; }
    public Grade Grade { get; set; } = null!;
}

public class Course : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public int GradeId { get; set; }
    public Grade Grade { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string? CoverImageUrl { get; set; }
    public decimal Price { get; set; }
    public string? Semester { get; set; }
    public bool IsPublished { get; set; }

    public ICollection<Lesson> Lessons { get; set; } = new List<Lesson>();
    public ICollection<LiveSession> LiveSessions { get; set; } = new List<LiveSession>();
    public ICollection<Exam> Exams { get; set; } = new List<Exam>();
    public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}

public class Lesson : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? VideoUrl { get; set; }
    public int? DurationSeconds { get; set; }
    public int OrderIndex { get; set; }
    public bool IsFreePreview { get; set; }

    public ICollection<LessonFile> Files { get; set; } = new List<LessonFile>();
    public ICollection<LessonQuestion> Questions { get; set; } = new List<LessonQuestion>();
}

public class LessonFile : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public string FileUrl { get; set; } = null!;
    public string? FileName { get; set; }
    public string? FileType { get; set; }
}

// قسم أسئلة وأجوبة تحت كل درس: أي طالب عنده وصول للدرس (اشتراك فعّال أو معاينة مجانية) أو المدرس
// المالك يقدر يسأل سؤال، والردود عليه ممكن تيجي من المدرس أو من أي طالب تاني عنده نفس الوصول
// (نفس فكرة قسم الأسئلة في يوديمي) - راجع GetLessonQuestionsQuery/AskLessonQuestionCommand
public class LessonQuestion : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Null لما يكون السؤال نقاش عام على مستوى المادة كلها مش تحت درس معيّن (راجع نقاش المادة العام)
    public int? LessonId { get; set; }
    public Lesson? Lesson { get; set; }

    // موجودة دايمًا (سواء السؤال تحت درس أو عام على المادة) - بتسهّل التحقق من الصلاحيات
    // والإشعارات والبث الفوري من غير ما نحتاج نمر عبر Lesson في كل مرة
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;

    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Body { get; set; } = null!;

    // بيتحدد يدويًا من المدرس المالك (أو الإدارة) لما يعتبر السؤال "اتجاوب" - مجرد علامة تنظيمية،
    // مش شرط لإضافة ردود جديدة على نفس السؤال
    public bool IsResolved { get; set; }

    public ICollection<LessonQuestionReply> Replies { get; set; } = new List<LessonQuestionReply>();
    public ICollection<LessonQuestionUpvote> Upvotes { get; set; } = new List<LessonQuestionUpvote>();
}

public class LessonQuestionReply : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int LessonQuestionId { get; set; }
    public LessonQuestion LessonQuestion { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Body { get; set; } = null!;

    // منسوخة وقت الإنشاء من دور صاحب الرد الحالي - تستخدم في الفرونت إند لعرض شارة "رد المدرس"
    // من غير ما نحتاج نجيب أدوار كل الردود من جديد في كل طلب
    public bool IsFromTeacher { get; set; }

    public ICollection<LessonQuestionReplyUpvote> Upvotes { get; set; } = new List<LessonQuestionReplyUpvote>();
}

// تصويت "مفيد" على سؤال - سجل واحد بالضبط لكل (سؤال، مستخدم) بيفرضه Unique Index في
// LessonQuestionUpvoteConfiguration، عشان نمنع تصويت المستخدم أكتر من مرة على نفس السؤال
public class LessonQuestionUpvote : BaseEntity
{
    public int LessonQuestionId { get; set; }
    public LessonQuestion LessonQuestion { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}

public class LessonQuestionReplyUpvote : BaseEntity
{
    public int LessonQuestionReplyId { get; set; }
    public LessonQuestionReply LessonQuestionReply { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}

public class LiveSession : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Provider { get; set; } = null!; // Zoom, GoogleMeet, WebRTC
    public string? MeetingUrl { get; set; }
    public DateTime ScheduledAt { get; set; }
    public int? DurationMinutes { get; set; }
    public string? RecordingUrl { get; set; }
    public LiveSessionStatus Status { get; set; } = LiveSessionStatus.Scheduled;

    public ICollection<LiveSessionAttendance> Attendances { get; set; } = new List<LiveSessionAttendance>();
}

public class LiveSessionAttendance : BaseEntity
{
    public int LiveSessionId { get; set; }
    public LiveSession LiveSession { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateTime? JoinedAt { get; set; }
    public DateTime? LeftAt { get; set; }
}

// قائمة مفضلة الطالب - مواد حفظها للمراجعة لاحقًا من غير ما يشترك فيها. سطر واحد لكل
// (طالب، مادة) - إضافتها وحذفها مباشرة (مفيش داعي لحذف ناعم هنا، مجرد إشارة سريعة الزوال)
public class WishlistItem : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
}
