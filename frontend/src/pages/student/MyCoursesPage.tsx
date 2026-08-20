import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { BookOpen, ClipboardList, FileText, MessageCircleQuestion, PlayCircle, Radio, Video } from "lucide-react";
import { fetchMySubscriptions } from "../../lib/api/subscriptions";
import type { MySubscription } from "../../types/subscription";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Spinner } from "../../components/ui/Spinner";
import { ProgressBar } from "../../components/ui/ProgressBar";

const statusTone = {
  Active: "success",
  Expired: "danger",
  Cancelled: "neutral",
} as const;

export function MyCoursesPage() {
  const { t } = useTranslation();
  const [subscriptions, setSubscriptions] = useState<MySubscription[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  const statusLabel = {
    Active: t("common.statusActive"),
    Expired: t("common.statusExpired"),
    Cancelled: t("common.statusCancelled"),
  } as const;

  useEffect(() => {
    fetchMySubscriptions()
      .then(setSubscriptions)
      .finally(() => setIsLoading(false));
  }, []);

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-4xl px-3 sm:px-0">
      <h1 className="font-display text-xl font-extrabold text-ink sm:text-2xl">{t("myCourses.title")}</h1>

      {subscriptions.length === 0 ? (
        <Card className="mt-6 p-6 text-center sm:p-10">
          <BookOpen className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("myCourses.noSubscriptions")}</p>
          <Link to="/" className="mt-2 inline-block text-sm font-bold text-ink underline decoration-marker decoration-2">
            {t("common.browseCourses")}
          </Link>
        </Card>
      ) : (
        <div className="mt-6 space-y-3">
          {subscriptions.map((sub) => (
            <Card key={sub.courseId} className="flex flex-col gap-4 p-4 sm:flex-row sm:items-center sm:justify-between sm:p-5">
              <div className="min-w-0 flex-1">
                <div className="flex items-start justify-between gap-2 sm:block">
                  <p className="text-xs font-bold text-marker-dark">{sub.subjectName}</p>
                  <Badge tone={statusTone[sub.status]} className="sm:hidden">
                    {statusLabel[sub.status]}
                  </Badge>
                </div>
                <h3 className="mt-1 break-words font-display text-base font-bold text-ink sm:text-lg">{sub.title}</h3>
                <p className="mt-1 text-sm text-slate">{t("common.withTeacher", { name: sub.teacherName })}</p>

                {sub.totalLessons > 0 ? (
                  <div className="mt-3 max-w-xs">
                    <div className="flex items-center justify-between text-xs font-bold text-slate">
                      <span>{t("myCourses.lessonsProgress", { completed: sub.completedLessons, total: sub.totalLessons })}</span>
                      <span>{sub.completionPercentage}%</span>
                    </div>
                    <ProgressBar percentage={sub.completionPercentage} className="mt-1.5" />
                  </div>
                ) : (
                  <p className="mt-3 text-xs text-slate/70">{t("myCourses.noLessonsYet")}</p>
                )}

                {sub.nextLessonId ? (
                  <Link
                    to={`/dashboard/lessons/${sub.nextLessonId}/watch`}
                    className="mt-3 inline-flex items-center gap-1.5 text-sm font-bold text-marker-dark hover:underline"
                  >
                    <PlayCircle className="h-4 w-4 shrink-0" />
                    {sub.completedLessons > 0 ? t("myCourses.continue") : t("myCourses.start")}
                  </Link>
                ) : sub.totalLessons > 0 ? (
                  <p className="mt-3 text-sm font-bold text-pine">{t("myCourses.completed")}</p>
                ) : null}
              </div>
              <div className="flex flex-col gap-2 border-t border-ink/10 pt-3 sm:items-end sm:border-t-0 sm:pt-0">
                <Badge tone={statusTone[sub.status]} className="hidden sm:inline-flex">
                  {statusLabel[sub.status]}
                </Badge>
                <div className="grid grid-cols-2 gap-x-3 gap-y-2 sm:flex sm:flex-wrap sm:justify-end">
                  <Link
                    to={`/dashboard/my-courses/${sub.courseId}/lessons`}
                    className="flex items-center gap-1.5 text-sm font-bold text-ink hover:text-marker-dark"
                  >
                    <Video className="h-4 w-4 shrink-0" />
                    {t("common.lessons")}
                  </Link>
                  <Link
                    to={`/dashboard/my-courses/${sub.courseId}/live`}
                    className="flex items-center gap-1.5 text-sm font-bold text-ink hover:text-marker-dark"
                  >
                    <Radio className="h-4 w-4 shrink-0" />
                    {t("common.liveSessions")}
                  </Link>
                  <Link
                    to={`/dashboard/my-courses/${sub.courseId}/assignments`}
                    className="flex items-center gap-1.5 text-sm font-bold text-ink hover:text-marker-dark"
                  >
                    <FileText className="h-4 w-4 shrink-0" />
                    {t("common.assignments")}
                  </Link>
                  <Link
                    to={`/dashboard/my-courses/${sub.courseId}/discussion`}
                    className="flex items-center gap-1.5 text-sm font-bold text-ink hover:text-marker-dark"
                  >
                    <MessageCircleQuestion className="h-4 w-4 shrink-0" />
                    {t("common.discussion")}
                  </Link>
                  <Link
                    to={`/dashboard/my-courses/${sub.courseId}/exams`}
                    className="flex items-center gap-1.5 text-sm font-bold text-ink hover:text-marker-dark"
                  >
                    <ClipboardList className="h-4 w-4 shrink-0" />
                    {t("common.exams")}
                  </Link>
                </div>
              </div>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
