using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Attendance.Commands.MarkAttendance;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Attendance;

public class MarkAttendanceCommandHandlerTests
{
    private const int TeacherId = 20;
    private const int CourseId = 10;

    private static async Task<LiveSession> SeedLiveSessionAsync(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db, int teacherId = TeacherId)
    {
        var session = new LiveSession
        {
            CourseId = CourseId,
            TeacherId = teacherId,
            Title = "بث تجريبي",
            Provider = "Zoom",
            ScheduledAt = DateTime.UtcNow,
            Status = LiveSessionStatus.Ended,
        };
        db.LiveSessions.Add(session);
        await db.SaveChangesAsync();
        return session;
    }

    [Fact]
    public async Task Mark_NewEntries_CreatesAttendanceRecordsForEachStudent()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var session = await SeedLiveSessionAsync(db);

        var handler = new MarkAttendanceCommandHandler(db, gamification);
        var command = new MarkAttendanceCommand(session.Id, TeacherId, new List<AttendanceEntry>
        {
            new(1, AttendanceStatus.Present),
            new(2, AttendanceStatus.Absent),
            new(3, AttendanceStatus.Late),
        });

        await handler.Handle(command, CancellationToken.None);

        Assert.Equal(3, db.Attendances.Count());
        Assert.Equal(AttendanceStatus.Present, db.Attendances.Single(a => a.StudentId == 1).Status);
        Assert.Equal(AttendanceStatus.Absent, db.Attendances.Single(a => a.StudentId == 2).Status);
        Assert.Equal(AttendanceStatus.Late, db.Attendances.Single(a => a.StudentId == 3).Status);
    }

    [Fact]
    public async Task Mark_PresentStudents_AreAwardedGamificationPoints()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var session = await SeedLiveSessionAsync(db);

        var handler = new MarkAttendanceCommandHandler(db, gamification);
        var command = new MarkAttendanceCommand(session.Id, TeacherId, new List<AttendanceEntry>
        {
            new(1, AttendanceStatus.Present),
            new(2, AttendanceStatus.Absent),
        });

        await handler.Handle(command, CancellationToken.None);

        var awarded = Assert.Single(gamification.AwardedPoints);
        Assert.Equal(1, awarded.StudentId);
        Assert.Equal(5, awarded.Points);
        Assert.Equal(PointReason.AttendancePresent, awarded.Reason);
    }

    [Fact]
    public async Task Mark_AbsentOrLateStudents_AreNotAwardedPoints()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var session = await SeedLiveSessionAsync(db);

        var handler = new MarkAttendanceCommandHandler(db, gamification);
        var command = new MarkAttendanceCommand(session.Id, TeacherId, new List<AttendanceEntry>
        {
            new(1, AttendanceStatus.Absent),
            new(2, AttendanceStatus.Late),
        });

        await handler.Handle(command, CancellationToken.None);

        Assert.Empty(gamification.AwardedPoints);
    }

    [Fact]
    public async Task Mark_ExistingStudentRecord_UpdatesStatusInsteadOfCreatingDuplicate()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var session = await SeedLiveSessionAsync(db);

        db.Attendances.Add(new global::MonsaEdu.Domain.Entities.Attendance
        {
            StudentId = 1,
            LiveSessionId = session.Id,
            Status = AttendanceStatus.Absent,
            RecordedAt = DateTime.UtcNow.AddHours(-1),
        });
        await db.SaveChangesAsync();

        var handler = new MarkAttendanceCommandHandler(db, gamification);
        var command = new MarkAttendanceCommand(session.Id, TeacherId, new List<AttendanceEntry>
        {
            new(1, AttendanceStatus.Present),
        });

        await handler.Handle(command, CancellationToken.None);

        var record = Assert.Single(db.Attendances);
        Assert.Equal(AttendanceStatus.Present, record.Status);
        // اتحدّث فعلًا (نقاط اتضافت) بدل ما يتجاهل لأنه "متكرر"
        Assert.Single(gamification.AwardedPoints);
    }

    [Fact]
    public async Task Mark_ByTeacherWhoDoesNotOwnTheSession_ThrowsForbidden()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var session = await SeedLiveSessionAsync(db, teacherId: TeacherId);

        var handler = new MarkAttendanceCommandHandler(db, gamification);
        var command = new MarkAttendanceCommand(session.Id, TeacherId + 999, new List<AttendanceEntry>
        {
            new(1, AttendanceStatus.Present),
        });

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Empty(db.Attendances);
        Assert.Empty(gamification.AwardedPoints);
    }

    [Fact]
    public async Task Mark_UnknownLiveSession_ThrowsNotFound()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var handler = new MarkAttendanceCommandHandler(db, gamification);

        var command = new MarkAttendanceCommand(999_999, TeacherId, new List<AttendanceEntry>
        {
            new(1, AttendanceStatus.Present),
        });

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }
}
