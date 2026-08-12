namespace MonsaEdu.Infrastructure.Video;

// إعدادات تحويل الفيديو لـ HLS تكيفي (بند 4 - البث التكيفي) - بتتقرأ من قسم "VideoTranscoding"
// في appsettings.json. Enabled=true افتراضيًا (بعكس ميزات الذكاء الاصطناعي) لأن الميزة دي مش
// محتاجة مفتاح API خارجي مدفوع - بس بتعتمد على وجود ffmpeg فعليًا على السيرفر (متضمّن في
// Dockerfile الرسمي للمشروع)، فلو مش موجود الخدمة بترجع IsEnabled=false تلقائيًا وقت التشغيل
// (راجع FfmpegVideoTranscodingService.IsEnabled) من غير ما حد يحتاج يعطّلها يدويًا
public class VideoTranscodingSettings
{
    public bool Enabled { get; set; } = true;

    // مسار تنفيذ ffmpeg - "ffmpeg" الافتراضي يعتمد على إنه متاح في PATH (زي ما هو الحال في
    // صورة Docker الرسمية للمشروع بعد تثبيته - راجع Dockerfile)
    public string FfmpegPath { get; set; } = "ffmpeg";

    // مهلة أقصى لعملية التحويل الكاملة (كل الجودات) - فيديوهات طويلة جدًا ممكن تاخد وقت أطول من
    // المعتاد؛ لو اتخطّت المهلة، العملية بتتوقف والفيديو الخام يفضل شغال عادي (تحويل فشل بهدوء)
    public int TimeoutMinutes { get; set; } = 30;
}
