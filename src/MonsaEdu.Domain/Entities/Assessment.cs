using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

public class QuestionBank : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public int SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;
    public string QuestionText { get; set; } = null!;
    public QuestionType QuestionType { get; set; }
    public decimal Marks { get; set; } = 1;
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Medium;

    public ICollection<QuestionChoice> Choices { get; set; } = new List<QuestionChoice>();
}

public class QuestionChoice : BaseEntity
{
    public int QuestionId { get; set; }
    public QuestionBank Question { get; set; } = null!;
    public string ChoiceText { get; set; } = null!;
    public bool IsCorrect { get; set; }
    public int OrderIndex { get; set; }
}

public class Exam : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public string Title { get; set; } = null!;
    public int DurationMinutes { get; set; }
    public decimal? TotalMarks { get; set; }

    // نسبة النجاح المخصصة لهذا الامتحان (1-100). لو NULL، المستهلكون (زي تقرير نسبة النجاح في
    // لوحة تحكم الإدارة) بيستخدموا 50% كافتراضي معقول - راجع GetDashboardStatsQuery
    public int? PassingPercentage { get; set; }

    public bool ShuffleQuestions { get; set; } = true;
    public bool ShowResultImmediately { get; set; } = true;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    public ICollection<ExamQuestion> ExamQuestions { get; set; } = new List<ExamQuestion>();
    public ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
}

public class ExamQuestion
{
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;
    public int QuestionId { get; set; }
    public QuestionBank Question { get; set; } = null!;
    public int OrderIndex { get; set; }
    public decimal Marks { get; set; }
}

public class ExamAttempt : BaseEntity
{
    public int ExamId { get; set; }
    public Exam Exam { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }
    public decimal? TotalScore { get; set; }
    public ExamAttemptStatus Status { get; set; } = ExamAttemptStatus.InProgress;

    // عدد مرات رصد الطالب وهو بيبدّل تبويب المتصفح أو يقلل نافذة الامتحان أثناء المحاولة
    // (راجع RecordExamViolationCommand) - مؤشر لكشف الغش، مش دليل قاطع، فبيتعرض للمدرس
    // كتنبيه بس من غير أي إجراء تلقائي (زي إلغاء المحاولة) لتجنّب النتائج الإيجابية الكاذبة
    // (اتصال ضعيف، تبديل نافذة سهوًا...). التقييم النهائي بيفضل قرار المدرس
    public int TabSwitchCount { get; set; }

    public ICollection<ExamAnswer> Answers { get; set; } = new List<ExamAnswer>();
}

public class ExamAnswer : BaseEntity
{
    public int ExamAttemptId { get; set; }
    public ExamAttempt ExamAttempt { get; set; } = null!;
    public int QuestionId { get; set; }
    public QuestionBank Question { get; set; } = null!;
    public int? SelectedChoiceId { get; set; }
    public QuestionChoice? SelectedChoice { get; set; }
    public string? AnswerText { get; set; }
    public string? UploadedFileUrl { get; set; }
    public decimal? ObtainedMarks { get; set; }
    public bool? IsCorrect { get; set; }
    public string? TeacherFeedback { get; set; }
}
