using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.LiveSessions.Commands.CreateLiveSession;

public record CreateLiveSessionCommand(
    int CourseId,
    int TeacherId,
    string Title,
    string Provider, // Zoom, GoogleMeet, WebRTC
    string? MeetingUrl,
    DateTime ScheduledAt,
    int? DurationMinutes
) : IRequest<int>;

public class CreateLiveSessionCommandValidator : AbstractValidator<CreateLiveSessionCommand>
{
    public CreateLiveSessionCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Provider).NotEmpty();
        RuleFor(x => x.ScheduledAt).GreaterThan(DateTime.UtcNow).WithMessage("موعد البث لازم يكون في المستقبل.");
    }
}

public class CreateLiveSessionCommandHandler : IRequestHandler<CreateLiveSessionCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateLiveSessionCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateLiveSessionCommand request, CancellationToken cancellationToken)
    {
        var courseOwnedByTeacher = await _db.Courses
            .AnyAsync(c => c.Id == request.CourseId && c.TeacherId == request.TeacherId, cancellationToken);
        if (!courseOwnedByTeacher)
            throw new ForbiddenAccessException();

        var session = new LiveSession
        {
            CourseId = request.CourseId,
            TeacherId = request.TeacherId,
            Title = request.Title,
            Provider = request.Provider,
            MeetingUrl = request.MeetingUrl,
            ScheduledAt = request.ScheduledAt,
            DurationMinutes = request.DurationMinutes
        };

        _db.LiveSessions.Add(session);
        await _db.SaveChangesAsync(cancellationToken);

        return session.Id;
    }
}
