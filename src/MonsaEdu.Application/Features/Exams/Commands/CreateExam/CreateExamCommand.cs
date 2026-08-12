using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Exams.Commands.CreateExam;

public record ExamQuestionInput(int QuestionId, decimal Marks);

public record CreateExamCommand(
    int CourseId,
    int TeacherId,
    string Title,
    int DurationMinutes,
    bool ShuffleQuestions,
    bool ShowResultImmediately,
    DateTime? StartDate,
    DateTime? EndDate,
    List<ExamQuestionInput> Questions,
    int? PassingPercentage = null
) : IRequest<int>;

public class CreateExamCommandValidator : AbstractValidator<CreateExamCommand>
{
    public CreateExamCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DurationMinutes).GreaterThan(0);
        RuleFor(x => x.Questions).NotEmpty().WithMessage("لازم تختار سؤال واحد على الأقل من بنك الأسئلة.");
        RuleFor(x => x.PassingPercentage).InclusiveBetween(1, 100)
            .When(x => x.PassingPercentage.HasValue)
            .WithMessage("نسبة النجاح لازم تكون بين 1 و100.");
    }
}

public class CreateExamCommandHandler : IRequestHandler<CreateExamCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateExamCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateExamCommand request, CancellationToken cancellationToken)
    {
        var courseOwnedByTeacher = await _db.Courses
            .AnyAsync(c => c.Id == request.CourseId && c.TeacherId == request.TeacherId, cancellationToken);
        if (!courseOwnedByTeacher)
            throw new ForbiddenAccessException();

        var questionIds = request.Questions.Select(q => q.QuestionId).ToList();
        var validCount = await _db.QuestionBank.CountAsync(q => questionIds.Contains(q.Id), cancellationToken);
        if (validCount != questionIds.Count)
            throw new NotFoundException(nameof(QuestionBank), string.Join(",", questionIds));

        var exam = new Exam
        {
            CourseId = request.CourseId,
            TeacherId = request.TeacherId,
            Title = request.Title,
            DurationMinutes = request.DurationMinutes,
            ShuffleQuestions = request.ShuffleQuestions,
            ShowResultImmediately = request.ShowResultImmediately,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            TotalMarks = request.Questions.Sum(q => q.Marks),
            PassingPercentage = request.PassingPercentage
        };

        var order = 0;
        foreach (var q in request.Questions)
        {
            exam.ExamQuestions.Add(new ExamQuestion
            {
                QuestionId = q.QuestionId,
                Marks = q.Marks,
                OrderIndex = order++
            });
        }

        _db.Exams.Add(exam);
        await _db.SaveChangesAsync(cancellationToken);

        return exam.Id;
    }
}
