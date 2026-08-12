using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Common.Helpers;

// بيبني صف RefreshToken جديد بشكل موحّد لكل نقاط إنشاء الجلسة (Login/Register/RefreshToken..) -
// عشان مدة الصلاحية وطريقة الـ Hash وبيانات الجهاز تفضل متسقة في كل مكان بدل ما تتكرر 6 مرات
public static class RefreshTokenFactory
{
    // نفس المدة المستخدمة في AuthController لعمر كوكي التحديث - لو غيّرتها هنا غيّرها هناك كمان
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    // بيقص أي User-Agent طويل جدًا لحد 300 حرف قبل التخزين (بعض المتصفحات/الأجهزة بتبعت قيم طويلة جدًا)
    private const int MaxDeviceInfoLength = 300;

    public static RefreshToken Create(
        int userId, string rawToken, IJwtService jwt, Guid sessionId, string? deviceInfo, string? ipAddress)
    {
        return new RefreshToken
        {
            UserId = userId,
            Token = jwt.HashRefreshToken(rawToken),
            ExpiresAt = DateTime.UtcNow.Add(Lifetime),
            SessionId = sessionId,
            DeviceInfo = string.IsNullOrWhiteSpace(deviceInfo)
                ? null
                : deviceInfo.Length > MaxDeviceInfoLength ? deviceInfo[..MaxDeviceInfoLength] : deviceInfo,
            IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress,
        };
    }
}
