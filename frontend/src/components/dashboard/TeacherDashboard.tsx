import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { BookOpen, CheckCircle2, ClipboardCheck, ClipboardList, MessageCircleQuestion, Star, Wallet } from "lucide-react";
import { Card } from "../ui/Card";
import { Badge } from "../ui/Badge";
import { Spinner } from "../ui/Spinner";
import { StarRating } from "../ui/StarRating";
import { fetchTeacherActionItems, fetchTeacherCourses } from "../../lib/api/teacherCourses";
import { fetchMyEarnings } from "../../lib/api/payments";
import { fetchMyTeacherReviews } from "../../lib/api/reviews";
import type { TeacherActionItems, TeacherCourse } from "../../types/teacherCourse";
import type { TeacherEarnings } from "../../types/payment";
import type { TeacherReviews } from "../../types/review";

export function TeacherDashboard() {
  const { t, i18n } = useTranslation();
  const locale = i18n.language === "ar" ? "ar-EG" : "en-US";

  const [actionItems, setActionItems] = useState<TeacherActionItems | null>(null);
  const [earnings, setEarnings] = useState<TeacherEarnings | null>(null);
  const [courses, setCourses] = useState<TeacherCourse[] | null>(null);
  const [reviews, setReviews] = useState<TeacherReviews | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    Promise.all([
      fetchTeacherActionItems().catch(() => null),
      fetchMyEarnings().catch(() => null),
      fetchTeacherCourses().catch(() => []),
      fetchMyTeacherReviews(1, 3).catch(() => null),
    ]).then(([items, earn, teacherCourses, teacherReviews]) => {
      setActionItems(items);
      setEarnings(earn);
      setCourses(teacherCourses);
      setReviews(teacherReviews);
      setIsLoading(false);
    });
  }, []);

  const formatCurrency = (value: number) => t("common.egpAmount", { amount: value.toLocaleString(locale, { maximumFractionDigits: 2 }) });

  const totalActionItems =
    (actionItems?.totalPendingExamAttempts ?? 0) +
    (actionItems?.totalPendingAssignmentSubmissions ?? 0) +
    (actionItems?.totalUnansweredQuestions ?? 0);

  if (isLoading) {
    return (
      <div className="mt-6 flex justify-center py-16">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mt-6 flex flex-col gap-4">
      {/* Action Items - أعلى قيمة: أي حاجة محتاجة فعل من المدرّس دلوقتي */}
      <Card className="p-5">
        <h3 className="font-display text-lg font-extrabold text-ink">{t("teacherDashboard.actionItems.title")}</h3>

        {totalActionItems === 0 ? (
          <div className="mt-4 flex items-center gap-2 text-pine">
            <CheckCircle2 className="h-5 w-5" />
            <p className="font-bold">{t("teacherDashboard.actionItems.allClear")}</p>
          </div>
        ) : (
          <div className="mt-3 flex flex-col gap-2">
            {actionItems?.examsNeedingGrading.map((e) => (
              <Link
                key={`exam-${e.examId}`}
                to={`/dashboard/exams/${e.examId}/grading`}
                className="flex items-center justify-between rounded-xl border border-ink/10 p-3 transition hover:border-marker"
              >
                <div className="flex items-center gap-3">
                  <ClipboardCheck className="h-4 w-4 text-marker-dark" />
                  <div>
                    <p className="font-bold text-ink">{e.examTitle}</p>
                    <p className="text-xs text-slate">{e.courseTitle}</p>
                  </div>
                </div>
                <Badge tone="warning">{t("teacherDashboard.actionItems.attemptsCount", { count: e.pendingAttemptsCount })}</Badge>
              </Link>
            ))}

            {actionItems?.assignmentsNeedingGrading.map((a) => (
              <Link
                key={`assignment-${a.assignmentId}`}
                to={`/dashboard/assignments/${a.assignmentId}/submissions`}
                className="flex items-center justify-between rounded-xl border border-ink/10 p-3 transition hover:border-marker"
              >
                <div className="flex items-center gap-3">
                  <ClipboardList className="h-4 w-4 text-marker-dark" />
                  <div>
                    <p className="font-bold text-ink">{a.assignmentTitle}</p>
                    <p className="text-xs text-slate">{a.courseTitle}</p>
                  </div>
                </div>
                <Badge tone="warning">{t("teacherDashboard.actionItems.submissionsCount", { count: a.pendingSubmissionsCount })}</Badge>
              </Link>
            ))}

            {actionItems?.coursesWithUnansweredQuestions.map((c) => (
              <Link
                key={`questions-${c.courseId}`}
                to={`/dashboard/courses/${c.courseId}/manage`}
                className="flex items-center justify-between rounded-xl border border-ink/10 p-3 transition hover:border-marker"
              >
                <div className="flex items-center gap-3">
                  <MessageCircleQuestion className="h-4 w-4 text-marker-dark" />
                  <p className="font-bold text-ink">{c.courseTitle}</p>
                </div>
                <Badge tone="warning">{t("teacherDashboard.actionItems.questionsCount", { count: c.unansweredCount })}</Badge>
              </Link>
            ))}
          </div>
        )}
      </Card>

      {/* الأرباح */}
      {earnings && (
        <Link to="/dashboard/earnings">
          <Card className="flex flex-wrap items-center justify-between gap-3 p-5 transition hover:border-marker">
            <div className="flex items-center gap-3">
              <span className="flex h-11 w-11 items-center justify-center rounded-full bg-pine-light text-pine">
                <Wallet className="h-5 w-5" />
              </span>
              <div>
                <p className="font-bold text-ink">{t("teacherEarnings.availableBalance")}</p>
                <p className="text-sm text-slate">
                  {t("teacherDashboard.earnings.totalHint", { total: formatCurrency(earnings.totalEarnings) })}
                </p>
              </div>
            </div>
            <span className="font-display text-2xl font-extrabold text-pine">{formatCurrency(earnings.walletBalance)}</span>
          </Card>
        </Link>
      )}

      {/* أداء الكورسات */}
      {courses && courses.length > 0 && (
        <Card className="p-5">
          <h3 className="font-display text-lg font-extrabold text-ink">{t("teacherDashboard.courses.title")}</h3>
          <div className="mt-3 flex flex-col gap-2">
            {courses.slice(0, 5).map((c) => (
              <Link
                key={c.id}
                to={`/dashboard/courses/${c.id}/analytics`}
                className="flex items-center justify-between rounded-xl border border-ink/10 p-3 transition hover:border-marker"
              >
                <div className="flex items-center gap-3">
                  <BookOpen className="h-4 w-4 text-marker-dark" />
                  <div>
                    <p className="font-bold text-ink">{c.title}</p>
                    <p className="text-xs text-slate">{t("teacherDashboard.courses.lessonsCount", { count: c.lessonsCount })}</p>
                  </div>
                </div>
                <Badge tone={c.isPublished ? "success" : "neutral"}>
                  {c.isPublished ? t("teacherDashboard.courses.published") : t("teacherDashboard.courses.draft")}
                </Badge>
              </Link>
            ))}
          </div>
        </Card>
      )}

      {/* آخر التقييمات */}
      {reviews && reviews.items.length > 0 && (
        <Link to="/dashboard/reviews">
          <Card className="p-5 transition hover:border-marker">
            <div className="flex items-center justify-between">
              <h3 className="font-display text-lg font-extrabold text-ink">{t("teacherDashboard.reviews.title")}</h3>
              <span className="flex items-center gap-1 text-sm font-bold text-marker-dark">
                <Star className="h-4 w-4 fill-current" />
                {reviews.averageRating.toFixed(1)}
              </span>
            </div>
            <div className="mt-3 flex flex-col gap-3">
              {reviews.items.map((r) => (
                <div key={r.id} className="border-b border-ink/5 pb-3 last:border-0 last:pb-0">
                  <div className="flex items-center justify-between">
                    <p className="font-bold text-ink">{r.studentName}</p>
                    <StarRating value={r.rating} size={14} />
                  </div>
                  <p className="text-xs text-slate">{r.courseTitle}</p>
                  {r.comment && <p className="mt-1 text-sm text-ink">{r.comment}</p>}
                </div>
              ))}
            </div>
          </Card>
        </Link>
      )}
    </div>
  );
}
