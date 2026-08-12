using System.Text;
using System.Text.RegularExpressions;

namespace MonsaEdu.Application.Common.Utilities;

// أداة مقارنة نصوص عامة (بدون أي اعتماد خارجي/API) لكشف التشابه بين إجابتين مقاليتين -
// مبنية على "Shingling" (تقطيع النص لمجموعات كلمات متتالية) + Jaccard/Containment، وهي
// نفس الفكرة الأساسية اللي بتستخدمها أدوات كشف الانتحال المعروفة (Turnitin وغيرها) في مرحلة
// المقارنة الأولية، وكافية جدًا لحجم بيانات المنصة (مقارنة إجابات فصل دراسي واحد، مش الإنترنت كله)
public static class TextSimilarity
{
    // نتيجة المقارنة بين نصين: بنرجّع مقياسين مختلفين لأن كل واحد بيمسك حالة غش مختلفة
    public record ComparisonResult(double JaccardScore, double ContainmentScore)
    {
        // أعلى قيمة بين المقياسين - ده اللي بنصنّف عليه شدة التشابه. بنستخدم Containment
        // (نسبة التقاطع لأصغر النصين) عشان يمسك حالة "طالب لخّص/زوّد على إجابة زميله" اللي
        // فيها فرق كبير في الطول فبيبوّظ Jaccard العادي لوحده
        public double Score => Math.Max(JaccardScore, ContainmentScore);
    }

    // تطبيع مخصص للعربي: بيشيل التشكيل والتطويل، بيوحّد صور الألف/الياء/التاء المربوطة
    // (غلطات إملائية شائعة أو اختلافات كتابة مش المفروض تفرق في كشف النسخ)، وبيشيل علامات
    // الترقيم ويبسّط المسافات - عشان طالب مغيّر "أ" لـ "ا" أو حاطط علامات ترقيم زيادة
    // ميهربش من الكشف بسبب اختلاف شكلي بحت
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Trim());

        var normalized = sb.ToString();
        normalized = Regex.Replace(normalized, "[\u064B-\u0652\u0670\u0640]", ""); // تشكيل + تطويل
        normalized = normalized
            .Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا')
            .Replace('ى', 'ي').Replace('ة', 'ه');
        normalized = Regex.Replace(normalized, @"[^\p{L}\p{N}\s]", " "); // شيل علامات الترقيم
        normalized = Regex.Replace(normalized, @"\s+", " ").Trim();

        return normalized.ToLowerInvariant();
    }

    // مجموعة الكلمات (Word Shingles) بحجم متغيّر: بيتصغّر تلقائيًا للنصوص القصيرة عشان
    // نقدر نقارنها برضو، وبيرجع فاضي للنصوص القصيرة جدًا (أقل من 4 كلمات) لأن مفيش داعي
    // نحاول نكشف نسخ في إجابة سطرين - احتمال False Positive عالي جدًا مقابل فايدة ضعيفة
    public static HashSet<string> GetShingles(string normalizedText, int preferredSize = 6)
    {
        var words = normalizedText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 4)
            return [];

        var size = Math.Min(preferredSize, words.Length);
        var shingles = new HashSet<string>();
        for (var i = 0; i <= words.Length - size; i++)
            shingles.Add(string.Join(' ', words.Skip(i).Take(size)));

        return shingles;
    }

    public static ComparisonResult Compare(HashSet<string> a, HashSet<string> b)
    {
        if (a.Count == 0 || b.Count == 0)
            return new ComparisonResult(0, 0);

        var intersection = a.Intersect(b).Count();
        var union = a.Count + b.Count - intersection;

        var jaccard = union == 0 ? 0 : (double)intersection / union;
        var containment = (double)intersection / Math.Min(a.Count, b.Count);

        return new ComparisonResult(jaccard, containment);
    }

    // تصنيف بشري مفهوم لدرجة التشابه بدل ما المدرس يقرأ رقم عشري مجرد
    public static string SeverityLabel(double score) => score switch
    {
        >= 0.85 => "تطابق شبه كامل",
        >= 0.70 => "تشابه قوي جدًا",
        _ => "تشابه ملحوظ",
    };
}
