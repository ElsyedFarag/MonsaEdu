using MonsaEdu.Application.Features.Attendance.Commands.MarkAttendance;
using MonsaEdu.Application.Features.Auth.Commands.Login;
using MonsaEdu.Application.Features.Auth.Commands.RefreshToken;
using MonsaEdu.Application.Features.Auth.Commands.Register;
using MonsaEdu.Application.Features.Exams.Commands.SubmitExamAttempt;
using MonsaEdu.Application.Features.Payments.Commands.ConfirmPayment;
using MonsaEdu.Application.Features.Payments.Commands.InitiatePayment;
using MonsaEdu.Application.Features.Payments.Commands.RefundPayment;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Validators;

// اختبارات الـ Validators (FluentValidation) لوحدها، منفصلة عن اختبارات الـ Handlers -
// بتتأكد من قواعد التحقق (شكل المدخلات) بس، من غير أي لمس لقاعدة بيانات أو منطق عمل.
// كل اختبار بينادي Validate() مباشرة (مش عن طريق MediatR Pipeline) ويفحص IsValid/PropertyName.
public class CommandValidatorsTests
{
    // ===== LoginCommandValidator =====

    [Fact]
    public void Login_WithIdentifierAndPassword_IsValid()
    {
        var result = new LoginCommandValidator().Validate(new LoginCommand("student@monsaedu.com", "P@ssw0rd"));
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "P@ssw0rd")]
    [InlineData("student@monsaedu.com", "")]
    public void Login_WithMissingIdentifierOrPassword_IsInvalid(string identifier, string password)
    {
        var result = new LoginCommandValidator().Validate(new LoginCommand(identifier, password));
        Assert.False(result.IsValid);
    }

    // ===== RegisterCommandValidator =====

    [Fact]
    public void Register_WithAllRequiredFields_IsValid()
    {
        var command = new RegisterCommand("طالب جديد", "new@monsaedu.com", null, "P@ssw0rd1", null, null, 1);
        var result = new RegisterCommandValidator().Validate(command);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Register_WithEmptyFullName_IsInvalid()
    {
        var command = new RegisterCommand("", "new@monsaedu.com", null, "P@ssw0rd1", null, null, 1);
        var result = new RegisterCommandValidator().Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterCommand.FullName));
    }

    [Fact]
    public void Register_WithFullNameLongerThan150Chars_IsInvalid()
    {
        var tooLong = new string('أ', 151);
        var command = new RegisterCommand(tooLong, "new@monsaedu.com", null, "P@ssw0rd1", null, null, 1);
        var result = new RegisterCommandValidator().Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterCommand.FullName));
    }

    [Theory]
    [InlineData("short1")] // أقل من 8 حروف
    [InlineData("")]
    public void Register_WithWeakOrEmptyPassword_IsInvalid(string password)
    {
        var command = new RegisterCommand("طالب جديد", "new@monsaedu.com", null, password, null, null, 1);
        var result = new RegisterCommandValidator().Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterCommand.Password));
    }

    [Fact]
    public void Register_WithoutEmailOrPhone_IsInvalid()
    {
        var command = new RegisterCommand("طالب جديد", null, null, "P@ssw0rd1", null, null, 1);
        var result = new RegisterCommandValidator().Validate(command);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Register_WithPhoneOnlyAndNoEmail_IsValid()
    {
        var command = new RegisterCommand("طالب جديد", null, "01099998888", "P@ssw0rd1", null, null, 1);
        var result = new RegisterCommandValidator().Validate(command);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Register_WithNonPositiveGradeId_IsInvalid(int gradeId)
    {
        var command = new RegisterCommand("طالب جديد", "new@monsaedu.com", null, "P@ssw0rd1", null, null, gradeId);
        var result = new RegisterCommandValidator().Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterCommand.GradeId));
    }

    // ===== RefreshTokenCommandValidator =====

    [Fact]
    public void RefreshToken_WithNonEmptyToken_IsValid()
    {
        var result = new RefreshTokenCommandValidator().Validate(new RefreshTokenCommand("some-token"));
        Assert.True(result.IsValid);
    }

    [Fact]
    public void RefreshToken_WithEmptyToken_IsInvalid()
    {
        var result = new RefreshTokenCommandValidator().Validate(new RefreshTokenCommand(""));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RefreshTokenCommand.RefreshToken));
    }

    // ===== MarkAttendanceCommandValidator =====

    [Fact]
    public void MarkAttendance_WithAtLeastOneEntry_IsValid()
    {
        var command = new MarkAttendanceCommand(1, 1, new List<AttendanceEntry> { new(1, AttendanceStatus.Present) });
        var result = new MarkAttendanceCommandValidator().Validate(command);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void MarkAttendance_WithEmptyEntriesList_IsInvalid()
    {
        var command = new MarkAttendanceCommand(1, 1, new List<AttendanceEntry>());
        var result = new MarkAttendanceCommandValidator().Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(MarkAttendanceCommand.Entries));
    }

    // ===== InitiatePaymentCommandValidator =====

    [Fact]
    public void InitiatePayment_WithPositiveCourseAndPlanIds_IsValid()
    {
        var command = new InitiatePaymentCommand(1, 1, 10, 1, PaymentMethod.Card, null);
        var result = new InitiatePaymentCommandValidator().Validate(command);
        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(10, 0)]
    [InlineData(10, -1)]
    public void InitiatePayment_WithNonPositiveCourseOrPlanId_IsInvalid(int courseId, int planId)
    {
        var command = new InitiatePaymentCommand(1, 1, courseId, planId, PaymentMethod.Card, null);
        var result = new InitiatePaymentCommandValidator().Validate(command);
        Assert.False(result.IsValid);
    }

    // ===== ConfirmPaymentCommandValidator =====

    [Fact]
    public void ConfirmPayment_WithNonEmptyTransactionRef_IsValid()
    {
        var result = new ConfirmPaymentCommandValidator().Validate(new ConfirmPaymentCommand(1, "TXN-1", true));
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ConfirmPayment_WithEmptyTransactionRef_IsInvalid()
    {
        var result = new ConfirmPaymentCommandValidator().Validate(new ConfirmPaymentCommand(1, "", true));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(ConfirmPaymentCommand.TransactionRef));
    }

    // ===== RefundPaymentCommandValidator =====

    [Fact]
    public void RefundPayment_WithPositivePaymentIdAndReason_IsValid()
    {
        var result = new RefundPaymentCommandValidator().Validate(new RefundPaymentCommand(1, 1, "طلب الطالب"));
        Assert.True(result.IsValid);
    }

    [Fact]
    public void RefundPayment_WithNonPositivePaymentId_IsInvalid()
    {
        var result = new RefundPaymentCommandValidator().Validate(new RefundPaymentCommand(0, 1, "طلب الطالب"));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RefundPaymentCommand.PaymentId));
    }

    [Fact]
    public void RefundPayment_WithEmptyReason_IsInvalid()
    {
        var result = new RefundPaymentCommandValidator().Validate(new RefundPaymentCommand(1, 1, ""));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RefundPaymentCommand.Reason));
    }

    [Fact]
    public void RefundPayment_WithReasonLongerThan500Chars_IsInvalid()
    {
        var tooLong = new string('س', 501);
        var result = new RefundPaymentCommandValidator().Validate(new RefundPaymentCommand(1, 1, tooLong));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RefundPaymentCommand.Reason));
    }

    // ===== SubmitExamAttemptCommandValidator =====

    [Fact]
    public void SubmitExamAttempt_WithPositiveAttemptIdAndAnswers_IsValid()
    {
        var command = new SubmitExamAttemptCommand(1, 1, new List<AnswerInput> { new(1, 2, null, null) });
        var result = new SubmitExamAttemptCommandValidator().Validate(command);
        Assert.True(result.IsValid);
    }

    [Fact]
    public void SubmitExamAttempt_WithNonPositiveAttemptId_IsInvalid()
    {
        var command = new SubmitExamAttemptCommand(0, 1, new List<AnswerInput> { new(1, 2, null, null) });
        var result = new SubmitExamAttemptCommandValidator().Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SubmitExamAttemptCommand.AttemptId));
    }

    [Fact]
    public void SubmitExamAttempt_WithEmptyAnswersList_IsInvalid()
    {
        var command = new SubmitExamAttemptCommand(1, 1, new List<AnswerInput>());
        var result = new SubmitExamAttemptCommandValidator().Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(SubmitExamAttemptCommand.Answers));
    }
}
