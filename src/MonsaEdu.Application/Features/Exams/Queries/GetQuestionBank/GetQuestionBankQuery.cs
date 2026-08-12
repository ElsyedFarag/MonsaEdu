using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Queries.GetQuestionBank;

public record GetQuestionBankQuery(int TeacherId, int? SubjectId, QuestionType? Type) : IRequest<List<QuestionBankItemDto>>;

public record QuestionChoiceDto(int Id, string ChoiceText, bool IsCorrect);

public record QuestionBankItemDto(
    int Id, string QuestionText, QuestionType QuestionType, decimal Marks, DifficultyLevel Difficulty,
    List<QuestionChoiceDto> Choices, bool IsUsedInExam
);

public class GetQuestionBankQueryHandler : IRequestHandler<GetQuestionBankQuery, List<QuestionBankItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetQuestionBankQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<QuestionBankItemDto>> Handle(GetQuestionBankQuery request, CancellationToken cancellationToken)
    {
        var query = _db.QuestionBank.Where(q => q.TeacherId == request.TeacherId);

        if (request.SubjectId.HasValue) query = query.Where(q => q.SubjectId == request.SubjectId);
        if (request.Type.HasValue) query = query.Where(q => q.QuestionType == request.Type);

        var usedQuestionIds = await _db.Exams
            .SelectMany(e => e.ExamQuestions)
            .Select(eq => eq.QuestionId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return await query
            .Include(q => q.Choices)
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new QuestionBankItemDto(
                q.Id, q.QuestionText, q.QuestionType, q.Marks, q.Difficulty,
                q.Choices.OrderBy(c => c.OrderIndex).Select(c => new QuestionChoiceDto(c.Id, c.ChoiceText, c.IsCorrect)).ToList(),
                usedQuestionIds.Contains(q.Id)))
            .ToListAsync(cancellationToken);
    }
}
