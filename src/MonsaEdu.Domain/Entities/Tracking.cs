using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

public class Assignment : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public DateTime DueDate { get; set; }
    public decimal? MaxMarks { get; set; }

    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
}

public class AssignmentSubmission : BaseEntity
{
    public int AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public string? FileUrl { get; set; }
    public string? AnswerText { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public decimal? Marks { get; set; }
    public string? TeacherFeedback { get; set; }
    public SubmissionStatus Status { get; set; } = SubmissionStatus.Submitted;
}

public class Attendance : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int? LiveSessionId { get; set; }
    public LiveSession? LiveSession { get; set; }
    public AttendanceStatus Status { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}

public class Certificate : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public string? CertificateUrl { get; set; }
}

// تتبع تقدم الطالب في مشاهدة دروس مادة معيّنة - سطر واحد لكل (طالب، درس). بيتحدّث من الفرونت اند
// بشكل دوري وقت مشاهدة الفيديو (LastPositionSeconds، عشان "استكمل من حيث ما وقفت") ويتحدد
// IsCompleted تلقائيًا لو المشاهدة قربت من نهاية الفيديو، أو يدويًا لو الطالب دوس "تم الإكمال"
// (مفيد للدروس اللي من غير فيديو، زي الدروس اللي مرفقاتها ملفات بس)
public class LessonProgress : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int LastPositionSeconds { get; set; }
}
