namespace MonsaEdu.Infrastructure.Files;

// بيتحقق إن أول بايتات الملف (Magic Bytes / File Signature) بتتطابق فعليًا مع الامتداد المُعلن،
// عشان محدش يقدر يرفع ملف .html أو .js ويسميه .jpg أو يزوّر الـContent-Type بتاعه.
// الاعتماد على Content-Type أو الامتداد لوحدهم مش كافي لأنهم بيتبعتوا من المتصفح وقابلين للتزوير بسهولة.
public static class FileSignatureValidator
{
    // كل توقيع هو أول بايتات معروفة (Hex) لبداية الملف الفعلي، بغض النظر عن اسمه أو الـContent-Type المُرسل
    private static readonly Dictionary<string, byte[][]> SignaturesByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
        [".jpeg"] = new[] { new byte[] { 0xFF, 0xD8, 0xFF } },
        [".png"] = new[] { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } },
        [".gif"] = new[] { "GIF87a"u8.ToArray(), "GIF89a"u8.ToArray() },
        [".webp"] = new[] { "RIFF"u8.ToArray() }, // البايتات 8-11 لازم تبقى "WEBP" كمان - بيتفحص لوحده تحت
        [".pdf"] = new[] { "%PDF"u8.ToArray() },
        [".mp4"] = new[] { new byte[] { 0x66, 0x74, 0x79, 0x70 } }, // "ftyp" غالبًا في البايت 4، بيتفحص بمرونة تحت
        [".mov"] = new[] { new byte[] { 0x66, 0x74, 0x79, 0x70 } },
        [".m4v"] = new[] { new byte[] { 0x66, 0x74, 0x79, 0x70 } },
        [".webm"] = new[] { new byte[] { 0x1A, 0x45, 0xDF, 0xA3 } },
        // صيغ Office الحديثة (docx/pptx/xlsx) هي في الحقيقة أرشيف ZIP، فبتبدأ بنفس توقيع الـZIP
        [".docx"] = new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
        [".pptx"] = new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
        [".xlsx"] = new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
        [".zip"] = new[] { new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
        // صيغ Office القديمة (doc/ppt/xls) بتستخدم نفس التنسيق الثنائي المُركّب (OLE/CFB)
        [".doc"] = new[] { new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 } },
        [".ppt"] = new[] { new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 } },
        [".xls"] = new[] { new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 } },
    };

    // أقصى عدد بايتات محتاجينه من أول الملف عشان نتأكد من التوقيع (WEBP محتاج أطول توقيع: 12 بايت)
    public const int RequiredHeaderBytes = 16;

    public static bool HasKnownSignature(string extension)
        => SignaturesByExtension.ContainsKey(extension);

    public static bool MatchesSignature(string extension, byte[] header)
    {
        if (!SignaturesByExtension.TryGetValue(extension, out var signatures))
            return false; // امتداد مالوش توقيع معروف عندنا - يُرفض بشكل افتراضي (نتعامل معاه كأمان أولًا)

        // WEBP: يبدأ بـ RIFF (بايت 0-3) بعدها 4 بايتات لحجم الملف، وبعدين "WEBP" في البايت 8-11
        if (extension.Equals(".webp", StringComparison.OrdinalIgnoreCase))
        {
            if (header.Length < 12) return false;
            var riff = header[..4];
            var webp = header[8..12];
            return riff.SequenceEqual("RIFF"u8.ToArray()) && webp.SequenceEqual("WEBP"u8.ToArray());
        }

        // MP4/MOV/M4V: توقيع "ftyp" مش لازم يكون في أول 4 بايتات بالظبط، ممكن يتأخر شوية حسب حجم أول atom
        if (extension is ".mp4" or ".mov" or ".m4v")
        {
            if (header.Length < 12) return false;
            var ftyp = "ftyp"u8.ToArray();
            for (var offset = 0; offset <= 8; offset++)
            {
                if (header.Skip(offset).Take(4).SequenceEqual(ftyp))
                    return true;
            }
            return false;
        }

        return signatures.Any(sig => header.Length >= sig.Length && header[..sig.Length].SequenceEqual(sig));
    }
}
