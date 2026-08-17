import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { CheckCircle2, Lock, PlayCircle, Video } from "lucide-react";
import { fetchCourseLessons } from "../../lib/api/lessons";
import type { CourseLessonForStudent } from "../../types/course";
import { Card } from "../../components/ui/Card";
import { Spinner } from "../../components/ui/Spinner";

export function CourseLessonsPage() {
  const { t } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();
  const [lessons, setLessons] = useState<CourseLessonForStudent[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  const formatDuration = (seconds: number | null) => {
    if (!seconds) return null;
    return t("courseDetails.minutes", { count: Math.round(seconds / 60) });
  };

  useEffect(() => {
    if (!courseId) return;
    fetchCourseLessons(Number(courseId))
      .then(setLessons)
      .finally(() => setIsLoading(false));
  }, [courseId]);

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  // نسبة الإتمام محسوبة محليًا من نفس قائمة الدروس (فيها isCompleted لكل درس أصلًا) - مفيش
  // داعي لنداء API منفصل هنا بس عشان شريط تقدم بسيط زي ده
  const completedCount = lessons.filter((l) => l.isCompleted).length;
  const progressPercent = lessons.length > 0 ? Math.round((completedCount / lessons.length) * 100) : 0;

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("courseLessons.title")}</h1>

      {lessons.length > 0 && (
        <Card className="mt-4 p-4">
          <div className="flex items-center justify-between text-sm font-bold text-ink">
            <span>{t("courseLessons.progressLabel", { completed: completedCount, total: lessons.length })}</span>
            <span className="text-pine">{progressPercent}%</span>
          </div>
          <div className="mt-2 h-2 w-full overflow-hidden rounded-full bg-ink/10">
            <div className="h-full rounded-full bg-pine transition-all" style={{ width: `${progressPercent}%` }} />
          </div>
        </Card>
      )}

      {lessons.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <Video className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("courseLessons.empty")}</p>
        </Card>
      ) : (
        <div className="mt-6 space-y-3">
          {lessons.map((lesson) =>
            lesson.canWatch ? (
              <Link key={lesson.id} to={`/dashboard/lessons/${lesson.id}/watch`}>
                <Card className="flex flex-wrap items-center justify-between gap-3 p-4 transition-colors hover:bg-ink/5">
                  <div className="flex items-center gap-3">
                    {lesson.isCompleted ? (
                      <CheckCircle2 className="h-5 w-5 text-pine" />
                    ) : (
                      <PlayCircle className="h-5 w-5 text-pine" />
                    )}
                    <span className="font-bold text-ink">{lesson.title}</span>
                    {lesson.isFreePreview && (
                      <span className="rounded-full bg-marker/60 px-2 py-0.5 text-xs font-bold text-ink">{t("courseCard.free")}</span>
                    )}
                    {lesson.isCompleted && (
                      <span className="rounded-full bg-pine/10 px-2 py-0.5 text-xs font-bold text-pine">{t("courseLessons.completed")}</span>
                    )}
                  </div>
                  {formatDuration(lesson.durationSeconds) && (
                    <span className="text-sm text-slate">{formatDuration(lesson.durationSeconds)}</span>
                  )}
                </Card>
              </Link>
            ) : (
              <Card key={lesson.id} className="flex flex-wrap items-center justify-between gap-3 p-4 opacity-60">
                <div className="flex items-center gap-3">
                  <Lock className="h-5 w-5 text-slate" />
                  <span className="font-bold text-ink">{lesson.title}</span>
                </div>
                <span className="text-sm text-slate">{t("courseLessons.subscribeToUnlock")}</span>
              </Card>
            )
          )}
        </div>
      )}
    </div>
  );
}
