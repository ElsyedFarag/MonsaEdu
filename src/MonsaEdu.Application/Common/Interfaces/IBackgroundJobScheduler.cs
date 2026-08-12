namespace MonsaEdu.Application.Common.Interfaces;

// طبقة تجريد بسيطة فوق جدولة المهام الخلفية (Hangfire فعليًا) - عشان طبقة Application تفضل
// "Hangfire-agnostic" بالكامل زي كلاسات Jobs نفسها (راجع الكومنت في ExpireSubscriptionsJob)،
// من غير ما تحتاج ترجع للـ Api Layer عشان تجدول مهمة فورية (Fire-and-forget) من جوّه Handler.
// التسجيل الفعلي لمهام Hangfire الدورية (Recurring) لسه في Program.cs زي ما هو، الواجهة دي
// خاصة بس بمهام "فورية" بتتجدول رد فعل لحدث (زي رفع فيديو جديد) مش بجدول زمني ثابت.
public interface IBackgroundJobScheduler
{
    // بيجدول تحويل فيديو درس لصيغة HLS (بند 4 في وثيقة المتطلبات - البث التكيفي) في الخلفية،
    // من غير ما يعطّل استجابة الطلب الحالي (إنشاء/تعديل الدرس بيرجع فورًا للمدرس)
    void EnqueueLessonVideoTranscoding(int lessonId);
}
