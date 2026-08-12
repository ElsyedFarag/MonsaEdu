using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Application.Features.Exams.Commands.CreateExam;
using MonsaEdu.Application.Features.Exams.Commands.CreateQuestion;
using MonsaEdu.Application.Features.Exams.Commands.DeleteQuestion;
using MonsaEdu.Application.Features.Exams.Commands.GradeEssayAnswer;
using MonsaEdu.Application.Features.Exams.Commands.GenerateExamQuestions;
using MonsaEdu.Application.Features.Exams.Commands.SaveGeneratedQuestions;
using MonsaEdu.Application.Features.Exams.Commands.RecordExamViolation;
using MonsaEdu.Application.Features.Exams.Commands.StartExamAttempt;
using MonsaEdu.Application.Features.Exams.Commands.SubmitExamAttempt;
using MonsaEdu.Application.Features.Exams.Commands.SuggestEssayGrade;
using MonsaEdu.Application.Features.Exams.Commands.UpdateQuestion;
using MonsaEdu.Application.Features.Exams.Queries.GetCourseExams;
using MonsaEdu.Application.Features.Exams.Queries.GetExamAttemptResult;
using MonsaEdu.Application.Features.Exams.Queries.GetExamAttemptsForGrading;
using MonsaEdu.Application.Features.Exams.Queries.GetExamPlagiarismReport;
using MonsaEdu.Application.Features.Exams.Queries.GetQuestionBank;
using MonsaEdu.Application.Features.Exams.Queries.GetStudentExamAttempts;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExamsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public ExamsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // ===== بنك الأسئلة (المدرس) =====

    public record CreateQuestionRequest(int SubjectId, string QuestionText, QuestionType QuestionType, decimal Marks, DifficultyLevel Difficulty, List<QuestionChoiceInput>? Choices);

    [HttpPost("questions")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<ActionResult<int>> CreateQuestion(CreateQuestionRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        var command = new CreateQuestionCommand(teacherId, request.SubjectId, request.QuestionText, request.QuestionType, request.Marks, request.Difficulty, request.Choices);
        return Ok(await _mediator.Send(command));
    }

    [HttpGet("questions")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<ActionResult<List<QuestionBankItemDto>>> GetQuestionBank([FromQuery] int? subjectId, [FromQuery] QuestionType? type)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetQuestionBankQuery(teacherId, subjectId, type)));
    }

    public record UpdateQuestionRequest(string QuestionText, decimal Marks, DifficultyLevel Difficulty, List<QuestionChoiceInput>? Choices);

    [HttpPut("questions/{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<IActionResult> UpdateQuestion(int id, UpdateQuestionRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new UpdateQuestionCommand(id, teacherId, request.QuestionText, request.Marks, request.Difficulty, request.Choices));
        return NoContent();
    }

    [HttpDelete("questions/{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<IActionResult> DeleteQuestion(int id)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new DeleteQuestionCommand(id, teacherId));
        return NoContent();
    }

    // ===== توليد أسئلة بالذكاء الاصطناعي من محتوى درس (بند 3.14 في وثيقة المتطلبات) =====

    public record GenerateExamQuestionsRequest(int QuestionCount, QuestionType QuestionType, DifficultyLevel Difficulty, string? ExtraInstructions);

    [HttpPost("lessons/{lessonId:int}/generate-questions")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    [EnableRateLimiting("AiGenerationPolicy")]
    public async Task<ActionResult<GenerateExamQuestionsResult>> GenerateExamQuestions(int lessonId, GenerateExamQuestionsRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        var command = new GenerateExamQuestionsCommand(lessonId, teacherId, request.QuestionCount, request.QuestionType, request.Difficulty, request.ExtraInstructions);
        return Ok(await _mediator.Send(command));
    }

    public record SaveGeneratedQuestionsRequest(int SubjectId, List<SaveGeneratedQuestionInput> Questions);

    [HttpPost("questions/save-generated")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<ActionResult<List<int>>> SaveGeneratedQuestions(SaveGeneratedQuestionsRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new SaveGeneratedQuestionsCommand(teacherId, request.SubjectId, request.Questions)));
    }

    // ===== إنشاء الامتحان (المدرس) =====

    public record CreateExamRequest(int CourseId, string Title, int DurationMinutes, bool ShuffleQuestions, bool ShowResultImmediately, DateTime? StartDate, DateTime? EndDate, List<ExamQuestionInput> Questions, int? PassingPercentage = null);

    [HttpPost]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<ActionResult<int>> CreateExam(CreateExamRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        var command = new CreateExamCommand(
            request.CourseId, teacherId, request.Title, request.DurationMinutes,
            request.ShuffleQuestions, request.ShowResultImmediately, request.StartDate, request.EndDate, request.Questions,
            request.PassingPercentage);
        return Ok(await _mediator.Send(command));
    }

    // ===== أداء الامتحان (الطالب) =====

    [HttpGet("course/{courseId:int}")]
    [Authorize]
    public async Task<ActionResult<List<CourseExamDto>>> GetByCourse(int courseId)
    {
        int? studentId = User.IsInRole("Student") ? await _profile.RequireStudentIdAsync() : null;
        return Ok(await _mediator.Send(new GetCourseExamsQuery(courseId, studentId)));
    }

    [HttpPost("{examId:int}/start")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<StartExamAttemptResult>> Start(int examId)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new StartExamAttemptCommand(examId, studentId)));
    }

    [HttpPost("attempts/{attemptId:int}/submit")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<SubmitExamAttemptResult>> Submit(int attemptId, List<AnswerInput> answers)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new SubmitExamAttemptCommand(attemptId, studentId, answers)));
    }

    // كشف الغش (المستوى 1): تسجيل كل مرة يبدّل فيها الطالب تبويب/يصغّر نافذة الامتحان -
    // راجع الشرح الكامل في RecordExamViolationCommand
    [HttpPost("attempts/{attemptId:int}/violation")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<int>> RecordViolation(int attemptId)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new RecordExamViolationCommand(attemptId, studentId)));
    }

    [HttpGet("attempts/{attemptId:int}/result")]
    [Authorize]
    public async Task<ActionResult<ExamAttemptResultDto>> GetResult(int attemptId)
    {
        // الطالب يشوف نتيجته هو بس، والمدرس يشوف نتيجة امتحانه هو بس، والإدارة تشوف أي حاجة.
        // ملحوظة أمنية: لازم نحدد صلاحية الإدارة صراحةً (IsInRole) - مش بمجرد إن المستخدم
        // مش Student ومش Teacher (كان ده سبب ثغرة IDOR سابقة سمحت لأي دور تالت زي Parent
        // بتجاوز الفحص بالكامل والوصول لنتيجة أي طالب).
        int? studentId = null, teacherId = null;
        var isPrivilegedStaff = false;
        if (User.IsInRole("Student")) studentId = await _profile.RequireStudentIdAsync();
        else if (User.IsInRole("Teacher")) teacherId = await _profile.RequireTeacherIdAsync();
        else if (User.IsInRole("Admin") || User.IsInRole("SuperAdmin")) isPrivilegedStaff = true;

        return Ok(await _mediator.Send(new GetExamAttemptResultQuery(attemptId, studentId, teacherId, isPrivilegedStaff)));
    }

    [HttpGet("my-attempts")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<List<StudentExamAttemptDto>>> GetMyAttempts()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetStudentExamAttemptsQuery(studentId)));
    }

    // ===== التصحيح اليدوي (المدرس) =====

    [HttpGet("{examId:int}/attempts-for-grading")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<ActionResult<List<AttemptForGradingDto>>> GetAttemptsForGrading(int examId)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetExamAttemptsForGradingQuery(examId, teacherId)));
    }

    public record GradeEssayAnswerBody(decimal ObtainedMarks, string? TeacherFeedback);

    [HttpPut("answers/{examAnswerId:int}/grade")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<IActionResult> GradeEssay(int examAnswerId, GradeEssayAnswerBody body)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new GradeEssayAnswerCommand(examAnswerId, teacherId, body.ObtainedMarks, body.TeacherFeedback));
        return NoContent();
    }

    // اقتراح تصحيح أولي بالذكاء الاصطناعي للسؤال المقالي - اقتراح بس، المدرس بيراجعه ويأكّده
    // (أو يعدّله) بعدين عن طريق نفس إندبوينت الدرجة العادي فوق (answers/{id}/grade)
    public record SuggestEssayGradeBody(string? ModelAnswerOrRubric);

    [HttpPost("answers/{examAnswerId:int}/suggest-grade")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<ActionResult<SuggestEssayGradeResult>> SuggestEssayGrade(int examAnswerId, SuggestEssayGradeBody body)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new SuggestEssayGradeCommand(examAnswerId, teacherId, body.ModelAnswerOrRubric)));
    }

    // كشف التشابه/الغش بين إجابات الأسئلة المقالية - مجمّعة لكل سؤال لوحده (راجع
    // GetExamPlagiarismReportQueryHandler). questionId اختياري لو المدرس عايز يفحص سؤال بعينه بس
    [HttpGet("{examId:int}/plagiarism-report")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.ExamsManageOwn)]
    public async Task<ActionResult<ExamPlagiarismReportDto>> GetPlagiarismReport(int examId, [FromQuery] int? questionId = null)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetExamPlagiarismReportQuery(examId, teacherId, questionId)));
    }
}
