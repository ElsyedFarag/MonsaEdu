namespace MonsaEdu.Application.Common.Interfaces;

// بيحوّل هوية المستخدم المُصادَق عليه (من الـ JWT) لمعرّف الملف الشخصي المناسب (Teacher.Id / Student.Id / Parent.Id)
// بدل ما نثق في أي Id بييجي من العميل نفسه في الطلب - ده اللي بيمنع انتحال شخصية مستخدم تاني
public interface ICurrentUserProfileService
{
    int RequireUserId();
    Task<int> RequireTeacherIdAsync(CancellationToken cancellationToken = default);
    Task<int> RequireStudentIdAsync(CancellationToken cancellationToken = default);
    Task<int> RequireParentIdAsync(CancellationToken cancellationToken = default);
}
