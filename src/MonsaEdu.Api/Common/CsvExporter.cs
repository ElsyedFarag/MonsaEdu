using System.Text;

namespace MonsaEdu.Api.Common;

// مساعد بسيط لتصدير أي قائمة بيانات (مستخدمين، طلبات سحب، ...) كملف CSV قابل للتحميل وفتحه
// في Excel مباشرة. مش مكتبة تصدير عامة معقدة - مجرد تحويل نص بسيط بيغطي احتياج التقارير الأساسي
public static class CsvExporter
{
    public static byte[] ToCsvBytes(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string?>> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", headers.Select(Escape)));
        foreach (var row in rows)
            sb.AppendLine(string.Join(",", row.Select(Escape)));

        // BOM في الأول عشان Excel يفتح النص العربي UTF-8 صح من غير ما يبوّظ الترميز
        var preamble = Encoding.UTF8.GetPreamble();
        var content = Encoding.UTF8.GetBytes(sb.ToString());
        return preamble.Concat(content).ToArray();
    }

    // حروف لو القيمة بدأت بيها، برامج زي Excel/Google Sheets ممكن تفسّرها كبداية صيغة (Formula)
    // بدل ما تتعامل معها كنص عادي - وده اللي بيفتح باب CSV/Formula Injection (CWE-1236):
    // مستخدم يسجّل اسمه مثلًا "=HYPERLINK(...)" وبمجرد ما الإدارة تفتح ملف التصدير في Excel،
    // الصيغة بتتنفذ فعليًا (ممكن تسرّب بيانات أو في حالات أقدم تتفاعل مع DDE).
    private static readonly char[] FormulaTriggerChars = ['=', '+', '-', '@', '\t', '\r'];

    private static string Escape(string? value)
    {
        value ??= "";

        // لو القيمة بتبدأ بحرف صيغة، بنضيف علامة اقتباس أحادية قبلها عشان Excel يتعامل معاها
        // كنص بحت مش صيغة قابلة للتنفيذ - من غير ما نغيّر شكل القيمة للمستخدم اللي بيفتحها كنص عادي
        if (value.Length > 0 && FormulaTriggerChars.Contains(value[0]))
            value = "'" + value;

        // لو القيمة فيها فاصلة أو علامات تنصيص أو سطر جديد، لازم نحيطها بعلامات تنصيص
        // ونضاعف أي علامة تنصيص داخلية (قاعدة CSV القياسية - RFC 4180)
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
