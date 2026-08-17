import { useEffect, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import {
  Award,
  BookOpen,
  ClipboardList,
  Minus,
  PlayCircle,
  Radio,
  Trophy,
  TrendingDown,
  TrendingUp,
} from "lucide-react";
import { Card } from "../ui/Card";
import { ProgressBar } from "../ui/ProgressBar";
import { Spinner } from "../ui/Spinner";
import { ProgressLineChart } from "../charts/ProgressLineChart";
import { fetchMyGamificationSummary } from "../../lib/api/gamification";
import { fetchMyLearningAnalytics } from "../../lib/api/analytics";
import { fetchMySubscriptions } from "../../lib/api/subscriptions";
import { fetchMyCertificates } from "../../lib/api/certificates";
import { fetchCourseLiveSessions } from "../../lib/api/liveSessions";
import { fetchCourseAssignments } from "../../lib/api/assignments";
import type { MyGamificationSummary } from "../../types/gamification";
import type { LearningAnalytics } from "../../types/analytics";
import type { MySubscription } from "../../types/subscription";
import type { MyCertificate } from "../../types/certificate";
import type { CourseLiveSession } from "../../types/liveSession";
import type { CourseAssignment } from "../../types/assignment";

// كام يوم قدام نعتبر الواجب "مستحق قريب" في كارت التنبيهات
const ASSIGNMENT_DUE_SOON_DAYS = 5;

interface UpcomingLiveSession extends CourseLiveSession {
  courseId: number;
  courseTitle: string;
}

interface DueAssignment extends CourseAssignment {
  courseId: number;
  courseTitle: string;
}

export function StudentDashboard() {
  const { t, i18n } = useTranslation();
  const locale = i18n.language === "ar" ? "ar-EG" : "en-US";

  const [gamification, setGamification] = useState<MyGamificationSummary | null>(null);
  const [analytics, setAnalytics] = useState<LearningAnalytics | null>(null);
  const [subscriptions, setSubscriptions] = useState<MySubscription[] | null>(null);
  const [certificatesCount, setCertificatesCount] = useState<number | null>(null);
  const [upcomingSession, setUpcomingSession] = useState<UpcomingLiveSession | null>(null);
  const [dueAssignments, setDueAssignments] = useState<DueAssignment[]>([]);
  const [isLoadingCore, setIsLoadingCore] = useState(true);
  const [isLoadingExtras, setIsLoadingExtras] = useState(true);

  useEffect(() => {
    Promise.all([
      fetchMyGamificationSummary().catch(() => null),
      fetchMyLearningAnalytics().catch(() => null),
      fetchMySubscriptions().catch(() => []),
      fetchMyCertificates().then((list: MyCertificate[]) => list.length).catch(() => null),
    ])
      .then(([g, a, subs, certs]) => {
        setGamification(g);
        setAnalytics(a);
        setSubscriptions(subs);
        setCertificatesCount(certs);
      })
      .finally(() => setIsLoadingCore(false));
  }, []);

  // البث المباشر القادم والواجبات المستحقة مش عندها endpoint واحد يجيب بيانات كل موادي مرة
  // واحدة، فبنعمل loop على المواد النشطة اللي الطالب مشترك فيها ونجمّع النتيجة هنا
  useEffect(() => {
    if (subscriptions === null) return;
    const activeCourses = subscriptions.filter((s) => s.status === "Active");
    if (activeCourses.length === 0) {
      setIsLoadingExtras(false);
      return;
    }

    Promise.all(
      activeCourses.map((course) =>
        Promise.all([
          fetchCourseLiveSessions(course.courseId).catch(() => []),
          fetchCourseAssignments(course.courseId).catch(() => []),
        ]).then(([sessions, assignments]) => ({ course, sessions, assignments }))
      )
    )
      .then((results) => {
        const now = Date.now();

        const nextSession = results
          .flatMap(({ course, sessions }) =>
            sessions
              .filter((s) => s.status === "Scheduled" || s.status === "Live")
              .map((s) => ({ ...s, courseId: course.courseId, courseTitle: course.title }))
          )
          .sort((a, b) => new Date(a.scheduledAt).getTime() - new Date(b.scheduledAt).getTime())[0];

        const soonThreshold = now + ASSIGNMENT_DUE_SOON_DAYS * 24 * 60 * 60 * 1000;
        const soonAssignments = results
          .flatMap(({ course, assignments }) =>
            assignments.map((a) => ({ ...a, courseId: course.courseId, courseTitle: course.title }))
          )
          .filter((a) => {
            const due = new Date(a.dueDate).getTime();
            return due >= now && due <= soonThreshold;
          })
          .sort((a, b) => new Date(a.dueDate).getTime() - new Date(b.dueDate).getTime())
          .slice(0, 3);

        setUpcomingSession(nextSession ?? null);
        setDueAssignments(soonAssignments);
      })
      .finally(() => setIsLoadingExtras(false));
  }, [subscriptions]);

  const continueSubscription = useMemo(() => {
    if (!subscriptions) return null;
    return (
      subscriptions.find((s) => s.status === "Active" && s.nextLessonId !== null && s.completionPercentage < 100) ??
      null
    );
  }, [subscriptions]);

  const weakSubjects = analytics?.weakSubjects.slice(0, 3) ?? [];
  const trend = analytics?.summary.trendPercent ?? null;
  const TrendIcon = trend === null || trend === 0 ? Minus : trend > 0 ? TrendingUp : TrendingDown;
  const trendColor = trend === null || trend === 0 ? "text-ink" : trend > 0 ? "text-pine" : "text-clay";

  if (isLoadingCore) {
    return (
      <div className="mt-6 flex justify-center py-16">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mt-6 flex flex-col gap-4">
      {/* التقدّم الدراسي */}
      {analytics && analytics.summary.totalGradedItems > 0 && (
        <Link to="/dashboard/analytics">
          <Card className="p-5 transition hover:border-marker">
            <div className="flex items-center justify-between">
              <h3 className="font-display text-lg font-extrabold text-ink">{t("studentDashboard.progress.title")}</h3>
              <span className={`flex items-center gap-1 text-sm font-bold ${trendColor}`}>
                <TrendIcon className="h-4 w-4" />
                {trend === null ? "—" : `${trend > 0 ? "+" : ""}${trend}%`}
              </span>
            </div>
            <div className="mt-1 flex items-baseline gap-2">
              <span className="font-display text-3xl font-extrabold text-ink">
                {analytics.summary.overallAveragePercent ?? "—"}
                {analytics.summary.overallAveragePercent !== null && "%"}
              </span>
              <span className="text-sm text-slate">{t("studentDashboard.progress.overallAverage")}</span>
            </div>
            <div className="mt-3">
              <ProgressLineChart
                points={analytics.progressOverTime.slice(-8).map((p) => ({
                  label: new Date(p.date).toLocaleDateString(locale, { month: "short", day: "numeric" }),
                  value: p.percentScore,
                }))}
                height={100}
              />
            </div>
          </Card>
        </Link>
      )}

      {/* نقاط الضعف السريعة */}
      {weakSubjects.length > 0 && (
        <Card className="p-5">
          <h3 className="font-display text-lg font-extrabold text-ink">{t("studentDashboard.weakSubjects.title")}</h3>
          <div className="mt-3 flex flex-col gap-2">
            {weakSubjects.map((s) => (
              <Link
                key={s.subjectId}
                to="/dashboard/analytics"
                className="flex items-center justify-between rounded-xl border border-ink/10 p-3 transition hover:border-marker"
              >
                <span className="font-bold text-ink">{s.subjectName}</span>
                <span className="text-sm font-bold text-clay">{s.averagePercent}%</span>
              </Link>
            ))}
          </div>
        </Card>
      )}

      {/* استكمال آخر درس */}
      {continueSubscription && (
        <Link to={`/dashboard/lessons/${continueSubscription.nextLessonId}/watch`}>
          <Card className="flex flex-wrap items-center justify-between gap-3 p-5 transition hover:border-marker">
            <div className="flex items-center gap-3">
              <span className="flex h-11 w-11 items-center justify-center rounded-full bg-marker/20 text-marker-dark">
                <PlayCircle className="h-5 w-5" />
              </span>
              <div>
                <p className="font-bold text-ink">{t("studentDashboard.continueLesson.title")}</p>
                <p className="text-sm text-slate">{continueSubscription.nextLessonTitle}</p>
              </div>
            </div>
            <div className="w-24">
              <ProgressBar percentage={continueSubscription.completionPercentage} />
            </div>
          </Card>
        </Link>
      )}

      {isLoadingExtras ? (
        <div className="flex justify-center py-6">
          <Spinner className="h-6 w-6" />
        </div>
      ) : (
        <>
          {/* الحصة الجاية */}
          {upcomingSession && (
            <Link to={`/dashboard/my-courses/${upcomingSession.courseId}/live`}>
              <Card className="flex flex-wrap items-center justify-between gap-3 p-5 transition hover:border-marker">
                <div className="flex items-center gap-3">
                  <span className="flex h-11 w-11 items-center justify-center rounded-full bg-pine-light text-pine">
                    <Radio className="h-5 w-5" />
                  </span>
                  <div>
                    <p className="font-bold text-ink">{upcomingSession.title}</p>
                    <p className="text-sm text-slate">{upcomingSession.courseTitle}</p>
                  </div>
                </div>
                <span className="text-sm font-bold text-ink">
                  {new Date(upcomingSession.scheduledAt).toLocaleString(locale, {
                    weekday: "short",
                    hour: "2-digit",
                    minute: "2-digit",
                  })}
                </span>
              </Card>
            </Link>
          )}

          {/* واجبات مستحقة قريبًا */}
          {dueAssignments.length > 0 && (
            <Card className="p-5">
              <h3 className="font-display text-lg font-extrabold text-ink">{t("studentDashboard.dueAssignments.title")}</h3>
              <div className="mt-3 flex flex-col gap-2">
                {dueAssignments.map((a) => (
                  <Link
                    key={a.id}
                    to={`/dashboard/my-courses/${a.courseId}/assignments`}
                    className="flex items-center justify-between rounded-xl border border-ink/10 p-3 transition hover:border-marker"
                  >
                    <div className="flex items-center gap-3">
                      <ClipboardList className="h-4 w-4 text-marker-dark" />
                      <div>
                        <p className="font-bold text-ink">{a.title}</p>
                        <p className="text-xs text-slate">{a.courseTitle}</p>
                      </div>
                    </div>
                    <span className="text-xs font-bold text-clay">
                      {new Date(a.dueDate).toLocaleDateString(locale, { month: "short", day: "numeric" })}
                    </span>
                  </Link>
                ))}
              </div>
            </Card>
          )}
        </>
      )}

      {/* صف الشارات السريعة: نقاط الجيميفيكيشن + عداد الشهادات */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
        {gamification && (
          <Link to="/dashboard/gamification">
            <Card className="flex h-full items-center justify-between p-5 transition hover:border-marker">
              <div className="flex items-center gap-3">
                <span className="flex h-11 w-11 items-center justify-center rounded-full bg-marker/20 text-marker-dark">
                  <Trophy className="h-5 w-5" />
                </span>
                <div>
                  <p className="font-bold text-ink">{t("gamification.totalPoints")}</p>
                  <p className="text-sm text-slate">
                    {t("gamification.rankInGrade", { rank: gamification.rankInGrade, grade: gamification.gradeName })}
                  </p>
                </div>
              </div>
              <span className="font-display text-2xl font-extrabold text-marker-dark">{gamification.totalPoints}</span>
            </Card>
          </Link>
        )}

        {certificatesCount !== null && (
          <Link to="/dashboard/certificates">
            <Card className="flex h-full items-center justify-between p-5 transition hover:border-marker">
              <div className="flex items-center gap-3">
                <span className="flex h-11 w-11 items-center justify-center rounded-full bg-pine-light text-pine">
                  <Award className="h-5 w-5" />
                </span>
                <p className="font-bold text-ink">{t("studentDashboard.certificates.title")}</p>
              </div>
              <span className="font-display text-2xl font-extrabold text-pine">{certificatesCount}</span>
            </Card>
          </Link>
        )}
      </div>

      {!analytics?.summary.totalGradedItems && !continueSubscription && subscriptions?.length === 0 && (
        <Card className="p-8 text-center">
          <BookOpen className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("studentDashboard.empty.title")}</p>
          <Link to="/" className="mt-2 inline-block text-sm font-bold text-ink underline decoration-marker decoration-2">
            {t("common.browseCourses")}
          </Link>
        </Card>
      )}
    </div>
  );
}
