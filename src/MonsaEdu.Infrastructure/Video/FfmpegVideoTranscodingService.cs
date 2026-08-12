using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Video;

// تحويل فيديو خام لصيغة HLS بجودات متعددة (Adaptive Bitrate) عن طريق ffmpeg (سطر أوامر خارجي،
// مش مكتبة .NET - مثبّت في صورة Docker الرسمية للمشروع، راجع Dockerfile). بند 4 (الأداء) في
// وثيقة المتطلبات غير الوظيفية: "تشغيل سلس للفيديو عبر CDN مع دعم البث التكيفي".
//
// ملحوظة تصميم مهمة: IFileStorageService.UploadAsync بيدي كل ملف اسم عشوائي فريد (GUID) عمدًا
// (حماية من تعارض الأسماء)، وده معناه ملفات الـ playlist (.m3u8) متقدرش تشاور على ملفات الـ
// segments (.ts) بأسمائها النسبية العادية زي ما ffmpeg بيكتبها محليًا. الحل: بعد رفع كل الـ
// segments والحصول على روابطها العامة، بنعيد كتابة محتوى كل ملف m3u8 (variant وmaster) عشان
// يستخدم الروابط المطلقة (Absolute URLs) بدل الأسماء النسبية - ده جزء أساسي ومعتمد رسميًا من
// مواصفة HLS نفسها (RFC 8216)، مش حل بديل هش.
public class FfmpegVideoTranscodingService : IVideoTranscodingService
{
    // سلّم الجودات القياسي لمعظم فيديوهات الدروس التعليمية - 3 مستويات كافية لتغطية من إنترنت
    // ضعيف (360p) لحد شاشة كبيرة بإنترنت كويس (720p) من غير ما نضاعف وقت التحويل بجودات زيادة
    private static readonly (string Name, int Height, string VideoBitrate, string MaxRate, string BufSize, string AudioBitrate, string BandwidthForManifest, string Resolution)[] Renditions =
    [
        ("360p", 360, "800k", "856k", "1200k", "96k", "900000", "640x360"),
        ("480p", 480, "1400k", "1498k", "2100k", "128k", "1500000", "854x480"),
        ("720p", 720, "2800k", "2996k", "4200k", "128k", "2900000", "1280x720"),
    ];

    private readonly VideoTranscodingSettings _settings;
    private readonly IFileStorageService _fileStorage;
    private readonly IRemoteFileDownloader _downloader;
    private readonly ILogger<FfmpegVideoTranscodingService> _logger;

    public FfmpegVideoTranscodingService(
        IOptions<VideoTranscodingSettings> settings,
        IFileStorageService fileStorage,
        IRemoteFileDownloader downloader,
        ILogger<FfmpegVideoTranscodingService> logger)
    {
        _settings = settings.Value;
        _fileStorage = fileStorage;
        _downloader = downloader;
        _logger = logger;
    }

    // بنتأكد إن ffmpeg فعلًا موجود ومتاح للتشغيل وقت الطلب (مش مجرد قراءة Enabled من الإعدادات) -
    // لو حد شغّل المشروع بره Docker (أو صورة مخصصة من غير ffmpeg)، الميزة بتتعطّل تلقائيًا بهدوء
    // بدل ما كل محاولة رفع فيديو تفشل بمهلة انتظار طويلة
    public bool IsEnabled
    {
        get
        {
            if (!_settings.Enabled)
                return false;
            try
            {
                using var checkProcess = Process.Start(new ProcessStartInfo(_settings.FfmpegPath, "-version")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                });
                if (checkProcess is null)
                    return false;
                return checkProcess.WaitForExit(3000) && checkProcess.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }
    }

    public async Task<string?> TranscodeToAdaptiveHlsAsync(string sourceVideoUrl, string storageFolder, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return null;

        var workDir = Path.Combine(Path.GetTempPath(), $"hls-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);

        try
        {
            var downloaded = await _downloader.DownloadAsync(sourceVideoUrl, cancellationToken);
            if (downloaded is null)
            {
                _logger.LogWarning("تعذّر تحميل الفيديو المصدر للتحويل: {Url}", sourceVideoUrl);
                return null;
            }

            var sourcePath = Path.Combine(workDir, "source.mp4");
            await File.WriteAllBytesAsync(sourcePath, downloaded.Bytes, cancellationToken);

            // ملحوظة: الجودات الثلاثة بتتحوّل بالتتابع (Sequential) مش بالتوازي عمدًا - تحويل
            // فيديو أصلًا عملية مكثفة على المعالج، فتشغيل 3 عمليات ffmpeg بالتوازي على نفس السيرفر
            // ممكن يبطّئ الأداء العام للسيرفر (بما فيه استجابة الـ API نفسه) أكتر من ما يوفّر وقت
            var variantUrls = new Dictionary<string, string>();
            foreach (var rendition in Renditions)
            {
                var success = await RunFfmpegRenditionAsync(sourcePath, workDir, rendition, cancellationToken);
                if (!success)
                {
                    _logger.LogWarning("فشل تحويل جودة {Rendition} - هيتم تخطّيها", rendition.Name);
                    continue;
                }

                var variantUrl = await UploadRenditionAsync(workDir, rendition.Name, storageFolder, cancellationToken);
                if (variantUrl is not null)
                    variantUrls[rendition.Name] = variantUrl;
            }

            if (variantUrls.Count == 0)
                return null; // كل الجودات فشلت - مفيش داعي نرفع Master فاضي

            var masterContent = BuildMasterPlaylist(variantUrls);
            var masterBytes = Encoding.UTF8.GetBytes(masterContent);
            using var masterStream = new MemoryStream(masterBytes);
            var masterUrl = await _fileStorage.UploadAsync(
                masterStream, "master.m3u8", "application/vnd.apple.mpegurl", storageFolder, cancellationToken);

            return masterUrl;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل تحويل الفيديو {Url} لصيغة HLS", sourceVideoUrl);
            return null;
        }
        finally
        {
            try { Directory.Delete(workDir, recursive: true); } catch { /* تنظيف أفضل جهد - مش حرج */ }
        }
    }

    private async Task<bool> RunFfmpegRenditionAsync(
        string sourcePath, string workDir,
        (string Name, int Height, string VideoBitrate, string MaxRate, string BufSize, string AudioBitrate, string BandwidthForManifest, string Resolution) rendition,
        CancellationToken cancellationToken)
    {
        // -2 لعرض تلقائي بيحافظ على نسبة الأبعاد الأصلية، مع ضمان إنه رقم زوجي (شرط لازم لـ h264)
        var args =
            $"-y -i \"{sourcePath}\" " +
            $"-vf \"scale=-2:{rendition.Height}\" " +
            $"-c:v libx264 -preset veryfast -crf 20 -sc_threshold 0 -g 48 -keyint_min 48 " +
            $"-b:v {rendition.VideoBitrate} -maxrate {rendition.MaxRate} -bufsize {rendition.BufSize} " +
            $"-c:a aac -b:a {rendition.AudioBitrate} -ar 48000 " +
            $"-hls_time 6 -hls_playlist_type vod -hls_segment_filename \"{rendition.Name}_%03d.ts\" " +
            $"\"{rendition.Name}.m3u8\"";

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(_settings.FfmpegPath, args)
            {
                WorkingDirectory = workDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            }
        };

        process.Start();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromMinutes(_settings.TimeoutMinutes));

        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            return false;
        }

        return process.ExitCode == 0 && File.Exists(Path.Combine(workDir, $"{rendition.Name}.m3u8"));
    }

    private static void TryKill(Process process)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { /* أفضل جهد */ }
    }

    // بيرفع playlist الجودة (بعد ما نستبدل أسماء ملفات الـ segments فيه بروابطها المطلقة الفعلية
    // بعد الرفع) + كل ملفات الـ .ts بتاعتها، ويرجّع رابط playlist الجودة العام
    private async Task<string?> UploadRenditionAsync(string workDir, string renditionName, string storageFolder, CancellationToken cancellationToken)
    {
        var segmentFiles = Directory.GetFiles(workDir, $"{renditionName}_*.ts").OrderBy(f => f).ToList();
        if (segmentFiles.Count == 0)
            return null;

        var segmentUrls = new Dictionary<string, string>();
        foreach (var segmentPath in segmentFiles)
        {
            var bytes = await File.ReadAllBytesAsync(segmentPath, cancellationToken);
            using var stream = new MemoryStream(bytes);
            var fileName = Path.GetFileName(segmentPath);
            var url = await _fileStorage.UploadAsync(stream, fileName, "video/mp2t", storageFolder, cancellationToken);
            segmentUrls[fileName] = url;
        }

        var playlistPath = Path.Combine(workDir, $"{renditionName}.m3u8");
        var playlistLines = await File.ReadAllLinesAsync(playlistPath, cancellationToken);
        var rewrittenLines = playlistLines.Select(line =>
        {
            var trimmed = line.Trim();
            return segmentUrls.TryGetValue(trimmed, out var url) ? url : line;
        });

        var rewrittenContent = string.Join("\n", rewrittenLines);
        var rewrittenBytes = Encoding.UTF8.GetBytes(rewrittenContent);
        using var playlistStream = new MemoryStream(rewrittenBytes);
        return await _fileStorage.UploadAsync(
            playlistStream, $"{renditionName}.m3u8", "application/vnd.apple.mpegurl", storageFolder, cancellationToken);
    }

    private static string BuildMasterPlaylist(Dictionary<string, string> variantUrls)
    {
        var sb = new StringBuilder();
        sb.AppendLine("#EXTM3U");
        sb.AppendLine("#EXT-X-VERSION:3");

        foreach (var rendition in Renditions)
        {
            if (!variantUrls.TryGetValue(rendition.Name, out var url))
                continue;

            sb.AppendLine($"#EXT-X-STREAM-INF:BANDWIDTH={rendition.BandwidthForManifest},RESOLUTION={rendition.Resolution}");
            sb.AppendLine(url);
        }

        return sb.ToString();
    }
}
