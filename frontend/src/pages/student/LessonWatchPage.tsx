import { useEffect, useRef, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ChevronLeft, ChevronRight, CheckCircle2, FileDown, Lock, Sparkles } from "lucide-react";
import { fetchLessonWatch, summarizeLesson, updateLessonProgress } from "../../lib/api/lessons";
import { useHlsVideoSource } from "../../lib/hooks/useHlsVideoSource";
import { getEmbeddableVideo } from "../../lib/video";
import { getApiErrorMessage } from "../../lib/api/client";
import type { LessonWatch } from "../../types/course";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";
import { DiscussionSection } from "../../components/DiscussionSection";

// كل قد إيه نبعت تحديث تقدم المشاهدة للسيرفر وقت تشغيل الفيديو - مفيش داعي نبعت مع كل Frame،
// كل 15 ثانية كافية جدًا لتتبع دقيق من غير ما نضغط على الـ API بنداءات كتير
const PROGRESS_UPDATE_INTERVAL_SECONDS = 15;

export function LessonWatchPage() {
  const { t, i18n } = useTranslation();
  const isRtl = i18n.dir() === "rtl";
  // في RTL "السابق" بصريًا على اليمين و"التالي" على الشمال، والعكس في LTR
  const PrevIcon = isRtl ? ChevronRight : ChevronLeft;
  const NextIcon = isRtl ? ChevronLeft : ChevronRight;

  const { lessonId } = useParams<{ lessonId: string }>();
  const navigate = useNavigate();
  const [lesson, setLesson] = useState<LessonWatch | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [isCompleted, setIsCompleted] = useState(false);
  const [summary, setSummary] = useState<{ summaryAr: string; keyPointsAr: string[] } | null>(null);
  const [isSummarizing, setIsSummarizing] = useState(false);
  const [summaryError, setSummaryError] = useState<string | null>(null);

  const videoRef = useRef<HTMLVideoElement | null>(null);
  const lastReportedSecondRef = useRef(0);

  // روابط يوتيوب/فيميو (رابط خارجي بيتلصق بدل رفع ملف - راجع CourseManagePage.tsx) لازم
  // تتعرض جوه iframe مش عنصر <video> عادي، عشان كده مش بنوصّلها بـuseHlsVideoSource خالص
  const embeddableVideo = lesson?.videoUrl ? getEmbeddableVideo(lesson.videoUrl) : null;

  useHlsVideoSource(videoRef, embeddableVideo ? null : lesson?.videoUrl);

  useEffect(() => {
    if (!lessonId) return;
    setIsLoading(true);
    setError(null);
    setIsCompleted(false);
    setSummary(null);
    setSummaryError(null);
    lastReportedSecondRef.current = 0;
    fetchLessonWatch(Number(lessonId))
      .then((data) => {
        setLesson(data);
        setIsCompleted(data.isCompleted);
      })
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoading(false));
  }, [lessonId]);

  if (isLoading) {
    return (
      <div className="flex min-h-[60vh] items-center justify-center">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  if (error || !lesson) {
    return (
      <div className="mx-auto max-w-2xl py-16 text-center">
        <Lock className="mx-auto h-10 w-10 text-slate/50" />
        <p className="mt-4 font-bold text-ink">{error ?? t("lessonWatch.notFound")}</p>
        <Button className="mt-6" variant="ghost" onClick={() => navigate(-1)}>
          {t("lessonWatch.back")}
        </Button>
      </div>
    );
  }

  // استكمل الفيديو من حيث ما وقف الطالب المرة اللي فاتت (لو وقف بعد أول 5 ثواني ولسه باقي
  // أكتر من 5 ثواني على النهاية - من غير كده مفيش داعي نستكمل من نقطة قريبة من البداية أو النهاية)
  function handleLoadedMetadata() {
    const video = videoRef.current;
    if (!video || !lesson) return;
    const { lastPositionSeconds, durationSeconds } = lesson;
    if (lastPositionSeconds > 5 && (!durationSeconds || lastPositionSeconds < durationSeconds - 5)) {
      video.currentTime = lastPositionSeconds;
    }
  }

  function reportProgress(positionSeconds: number, markCompleted = false) {
    if (!lesson) return;
    updateLessonProgress(lesson.id, Math.floor(positionSeconds), markCompleted).catch(() => {
      // مش عملية حرجة - لو فشلت (مثلًا انقطاع مؤقت في الإنترنت) منقاطعش تجربة المشاهدة،
      // وهيتبعت تحديث تاني قريب بعد كده مع أول Timeupdate ناجح
    });
    if (markCompleted) setIsCompleted(true);
  }

  function handleTimeUpdate() {
    const video = videoRef.current;
    if (!video) return;
    const current = Math.floor(video.currentTime);
    if (current - lastReportedSecondRef.current >= PROGRESS_UPDATE_INTERVAL_SECONDS) {
      lastReportedSecondRef.current = current;
      reportProgress(current);
    }
  }

  function handleEnded() {
    const video = videoRef.current;
    reportProgress(video?.duration ?? lastReportedSecondRef.current, true);
  }

  async function handleSummarize() {
    if (!lesson) return;
    setSummaryError(null);
    setIsSummarizing(true);
    try {
      const result = await summarizeLesson(lesson.id);
      if (!result.isAvailable || !result.summaryAr) {
        setSummaryError(t("aiFeatures.summaryNotAvailable"));
        return;
      }
      setSummary({ summaryAr: result.summaryAr, keyPointsAr: result.keyPointsAr });
    } catch (err) {
      setSummaryError(getApiErrorMessage(err));
    } finally {
      setIsSummarizing(false);
    }
  }

  return (
    <div className="mx-auto max-w-4xl">
      <p className="text-sm font-bold text-marker-dark">{lesson.courseTitle}</p>
      <h1 className="mt-1 font-display text-2xl font-extrabold text-ink">{lesson.title}</h1>

      <Card className="mt-6 overflow-hidden p-0">
        {embeddableVideo ? (
          <iframe
            key={lesson.id}
            src={embeddableVideo.embedUrl}
            title={lesson.title}
            allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
            allowFullScreen
            className="aspect-video w-full border-0 bg-ink"
          />
        ) : lesson.videoUrl ? (
          <video
            key={lesson.id}
            ref={videoRef}
            controls
            onLoadedMetadata={handleLoadedMetadata}
            onTimeUpdate={handleTimeUpdate}
            onEnded={handleEnded}
            className="aspect-video w-full bg-ink"
          />
        ) : (
          <div className="flex aspect-video w-full items-center justify-center bg-ink/5 text-slate">
            {t("lessonWatch.videoUnavailable")}
          </div>
        )}
      </Card>

      <div className="mt-4 flex items-center justify-between">
        {isCompleted ? (
          <span className="flex items-center gap-2 text-sm font-bold text-pine">
            <CheckCircle2 className="h-5 w-5" />
            {t("lessonWatch.completed")}
          </span>
        ) : (
          <Button variant="ghost" size="sm" onClick={() => reportProgress(videoRef.current?.currentTime ?? 0, true)}>
            <CheckCircle2 className="h-4 w-4" />
            {t("lessonWatch.markComplete")}
          </Button>
        )}
        <Button variant="ghost" size="sm" isLoading={isSummarizing} onClick={handleSummarize}>
          <Sparkles className="h-4 w-4" />
          {t("aiFeatures.summarizeButton")}
        </Button>
      </div>

      {summaryError && <p className="mt-2 text-sm text-clay">{summaryError}</p>}

      {summary && (
        <Card className="mt-4 p-5">
          <h2 className="mb-2 flex items-center gap-1.5 font-display text-lg font-bold text-ink">
            <Sparkles className="h-4 w-4 text-marker-dark" />
            {t("aiFeatures.summaryTitle")}
          </h2>
          <p className="text-sm leading-relaxed text-ink/80">{summary.summaryAr}</p>
          {summary.keyPointsAr.length > 0 && (
            <div className="mt-3">
              <p className="text-sm font-bold text-ink">{t("aiFeatures.summaryKeyPoints")}</p>
              <ul className="mt-1.5 list-disc space-y-1 ps-5">
                {summary.keyPointsAr.map((point, i) => (
                  <li key={i} className="text-sm text-ink/80">
                    {point}
                  </li>
                ))}
              </ul>
            </div>
          )}
        </Card>
      )}

      {lesson.files.length > 0 && (
        <Card className="mt-6 p-5">
          <h2 className="mb-3 font-display text-lg font-bold text-ink">{t("lessonWatch.attachments")}</h2>
          <ul className="space-y-2">
            {lesson.files.map((file) => (
              <li key={file.id}>
                <a
                  href={file.fileUrl}
                  target="_blank"
                  rel="noreferrer"
                  className="flex items-center gap-2 rounded-lg bg-ink/5 px-4 py-2.5 text-sm font-bold text-ink hover:bg-ink/10"
                >
                  <FileDown className="h-4 w-4" />
                  {file.fileName || t("lessonWatch.downloadFile")}
                </a>
              </li>
            ))}
          </ul>
        </Card>
      )}

      <div className="mt-6 flex items-center justify-between">
        {lesson.previousLessonId ? (
          <Link to={`/dashboard/lessons/${lesson.previousLessonId}/watch`}>
            <Button variant="ghost" size="sm">
              <PrevIcon className="h-4 w-4" />
              {t("lessonWatch.previousLesson")}
            </Button>
          </Link>
        ) : (
          <span />
        )}
        {lesson.nextLessonId ? (
          <Link to={`/dashboard/lessons/${lesson.nextLessonId}/watch`}>
            <Button size="sm">
              {t("lessonWatch.nextLesson")}
              <NextIcon className="h-4 w-4" />
            </Button>
          </Link>
        ) : (
          <span />
        )}
      </div>

      <DiscussionSection scope={{ type: "lesson", lessonId: lesson.id }} />
    </div>
  );
}
