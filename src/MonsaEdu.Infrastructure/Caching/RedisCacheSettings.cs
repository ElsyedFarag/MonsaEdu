namespace MonsaEdu.Infrastructure.Caching;

// إعدادات Redis (قسم "Caching:Redis" في appsettings.json) - مستخدمة بس لو Caching:Provider
// = "Redis" (راجع DependencyInjection.cs). لو ضاعت من غير قصد وProvider لسه Redis، الاتصال
// هيفشل والتطبيق برضو مش هيقع (AbortOnConnectFail = false) - بس كل الكاش هيبقى Cache Miss دايمًا.
public class RedisCacheSettings
{
    // مثال: "localhost:6379" أو "your-redis-host:6379,password=...,ssl=True,abortConnect=False"
    public string ConnectionString { get; set; } = "localhost:6379";

    // بادئة لكل مفاتيح الكاش في Redis - مفيدة لو نفس سيرفر Redis مستخدم لأكتر من بيئة
    // (Dev/Staging/Production) أو أكتر من مشروع، عشان مفاتيح بعض ما تتصادمش
    public string InstanceName { get; set; } = "MonsaEdu:";
}
