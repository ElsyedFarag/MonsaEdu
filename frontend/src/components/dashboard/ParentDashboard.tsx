import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { AlertTriangle, TrendingDown, TrendingUp, Minus, Plus, Users } from "lucide-react";
import { Card } from "../ui/Card";
import { Badge } from "../ui/Badge";
import { Button } from "../ui/Button";
import { Spinner } from "../ui/Spinner";
import { fetchMyStudents } from "../../lib/api/parents";
import { fetchChildAttendance } from "../../lib/api/attendance";
import { fetchChildLearningAnalytics } from "../../lib/api/analytics";
import type { LinkedStudent } from "../../types/parent";
import type { AttendanceRecord } from "../../types/attendance";
import type { LearningAnalytics } from "../../types/analytics";

// تنبيه غياب بيفضل يظهر لحد كام يوم بعد الحصة الفايتة قبل ما نعتبره "قديم" ونستبعده
const RECENT_ABSENCE_WINDOW_DAYS = 14;

interface ChildSummary {
  student: LinkedStudent;
  attendanceRatePercent: number | null;
  recentAbsence: AttendanceRecord | null;
  analytics: LearningAnalytics | null;
}

export function ParentDashboard() {
  const { t, i18n } = useTranslation();
  const locale = i18n.language === "ar" ? "ar-EG" : "en-US";

  const [students, setStudents] = useState<LinkedStudent[] | null>(null);
  const [childSummaries, setChildSummaries] = useState<ChildSummary[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchMyStudents()
      .then(setStudents)
      .catch(() => setStudents([]));
  }, []);

  useEffect(() => {
    if (students === null) return;
    const approvedChildren = students.filter((s) => s.status === "Approved");
    if (approvedChildren.length === 0) {
      setIsLoading(false);
      return;
    }

    const cutoff = Date.now() - RECENT_ABSENCE_WINDOW_DAYS * 24 * 60 * 60 * 1000;

    Promise.all(
      approvedChildren.map((student) =>
        Promise.all([
          fetchChildAttendance(student.studentId).catch(() => []),
          fetchChildLearningAnalytics(student.studentId).catch(() => null),
        ]).then(([attendance, analytics]) => {
          const attendanceRatePercent =
            attendance.length > 0
              ? Math.round((attendance.filter((r) => r.status !== "Absent").length / attendance.length) * 100)
              : null;

          const recentAbsence =
            attendance
              .filter((r) => r.status === "Absent" && new Date(r.recordedAt).getTime() >= cutoff)
              .sort((a, b) => new Date(b.recordedAt).getTime() - new Date(a.recordedAt).getTime())[0] ?? null;

          return { student, attendanceRatePercent, recentAbsence, analytics } satisfies ChildSummary;
        })
      )
    )
      .then(setChildSummaries)
      .finally(() => setIsLoading(false));
  }, [students]);

  if (isLoading) {
    return (
      <div className="mt-6 flex justify-center py-16">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  const pendingOrRejected = (students ?? []).filter((s) => s.status !== "Approved");

  return (
    <div className="mt-6 flex flex-col gap-4">
      {students && students.length === 0 && (
        <Card className="p-8 text-center">
          <Users className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("myStudents.empty")}</p>
          <Link to="/dashboard/students">
            <Button size="sm" className="mt-4">
              <Plus className="h-4 w-4" />
              {t("myStudents.linkNewChild")}
            </Button>
          </Link>
        </Card>
      )}

      {childSummaries.map(({ student, attendanceRatePercent, recentAbsence, analytics }) => {
        const trend = analytics?.summary.trendPercent ?? null;
        const TrendIcon = trend === null || trend === 0 ? Minus : trend > 0 ? TrendingUp : TrendingDown;
        const trendColor = trend === null || trend === 0 ? "text-ink" : trend > 0 ? "text-pine" : "text-clay";
        const attendanceTone = attendanceRatePercent === null ? "neutral" : attendanceRatePercent >= 80 ? "success" : attendanceRatePercent >= 60 ? "warning" : "danger";

        return (
          <Card key={student.studentId} className="p-5">
            <div className="flex items-center justify-between">
              <div>
                <h3 className="font-display text-lg font-extrabold text-ink">{student.studentName}</h3>
                <p className="text-sm text-slate">{student.gradeName}</p>
              </div>
              <Link to="/dashboard/students" className="text-sm font-bold text-ink underline decoration-marker decoration-2">
                {t("parentDashboard.viewDetails")}
              </Link>
            </div>

            {recentAbsence && (
              <div className="mt-3 flex items-center gap-2 rounded-xl bg-clay-light p-3 text-clay">
                <AlertTriangle className="h-4 w-4 shrink-0" />
                <p className="text-sm font-bold">
                  {t("parentDashboard.absenceAlert", {
                    course: recentAbsence.courseTitle,
                    date: new Date(recentAbsence.recordedAt).toLocaleDateString(locale, { month: "short", day: "numeric" }),
                  })}
                </p>
              </div>
            )}

            <div className="mt-4 grid grid-cols-2 gap-3">
              <div className="rounded-xl border border-ink/10 p-3">
                <p className="text-xs font-bold text-slate">{t("parentDashboard.attendanceRate")}</p>
                {attendanceRatePercent === null ? (
                  <p className="mt-1 font-display text-xl font-extrabold text-ink">—</p>
                ) : (
                  <Badge tone={attendanceTone}>{attendanceRatePercent}%</Badge>
                )}
              </div>
              <div className="rounded-xl border border-ink/10 p-3">
                <p className="text-xs font-bold text-slate">{t("parentDashboard.averageGrade")}</p>
                <div className="mt-1 flex items-center gap-2">
                  <p className="font-display text-xl font-extrabold text-ink">
                    {analytics?.summary.overallAveragePercent ?? "—"}
                    {analytics?.summary.overallAveragePercent != null && "%"}
                  </p>
                  {analytics && (
                    <span className={`flex items-center text-xs font-bold ${trendColor}`}>
                      <TrendIcon className="h-3.5 w-3.5" />
                    </span>
                  )}
                </div>
              </div>
            </div>
          </Card>
        );
      })}

      {pendingOrRejected.length > 0 && (
        <Card className="p-5">
          <h3 className="font-display text-lg font-extrabold text-ink">{t("parentDashboard.otherLinks")}</h3>
          <div className="mt-3 flex flex-col gap-2">
            {pendingOrRejected.map((s) => (
              <div key={s.studentId} className="flex items-center justify-between rounded-xl border border-ink/10 p-3">
                <p className="font-bold text-ink">{s.studentName}</p>
                <Badge tone={s.status === "Pending" ? "warning" : "danger"}>
                  {s.status === "Pending" ? t("myStudents.statusPending") : t("myStudents.statusRejected")}
                </Badge>
              </div>
            ))}
          </div>
        </Card>
      )}
    </div>
  );
}
