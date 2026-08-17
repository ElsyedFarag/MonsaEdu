import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ArrowRight, Users } from "lucide-react";
import { fetchCourseAnalytics, fetchCourseStudentAnalytics } from "../../lib/api/analytics";
import type { CourseAnalytics, LearningAnalytics } from "../../types/analytics";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Modal } from "../../components/ui/Modal";
import { Spinner } from "../../components/ui/Spinner";
import { ProgressLineChart } from "../../components/charts/ProgressLineChart";
import { WeaknessBarList } from "../../components/charts/WeaknessBarList";
import { LearningAnalyticsView } from "../../components/analytics/LearningAnalyticsView";

function performanceTone(percent: number): "success" | "warning" | "danger" {
  if (percent < 50) return "danger";
  if (percent < 75) return "warning";
  return "success";
}

function StudentDrilldownModal({ courseId, studentId, studentName, onClose }: { courseId: number; studentId: number; studentName: string; onClose: () => void }) {
  const { t } = useTranslation();
  const [data, setData] = useState<LearningAnalytics | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchCourseStudentAnalytics(courseId, studentId)
      .then(setData)
      .finally(() => setIsLoading(false));
  }, [courseId, studentId]);

  return (
    <Modal title={studentName} onClose={onClose}>
      {isLoading || !data ? (
        <div className="flex justify-center py-10">
          <Spinner className="h-6 w-6" />
        </div>
      ) : (
        <LearningAnalyticsView data={data} />
      )}
      <p className="mt-4 text-xs text-slate">{t("courseAnalytics.drilldownHint")}</p>
    </Modal>
  );
}

export function CourseAnalyticsPage() {
  const { t } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();
  const id = Number(courseId);

  const [data, setData] = useState<CourseAnalytics | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [selectedStudent, setSelectedStudent] = useState<{ id: number; name: string } | null>(null);

  useEffect(() => {
    fetchCourseAnalytics(id)
      .then(setData)
      .finally(() => setIsLoading(false));
  }, [id]);

  if (isLoading || !data) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  const hasData = data.classProgressOverTime.length > 0;

  return (
    <div className="mx-auto max-w-4xl">
      <Link to={`/dashboard/courses/${id}/manage`} className="inline-flex items-center gap-1 text-sm font-bold text-slate hover:text-ink">
        <ArrowRight className="h-4 w-4 rtl:rotate-180" />
        {t("courseAnalytics.backToCourse")}
      </Link>
      <h1 className="mt-2 font-display text-2xl font-extrabold text-ink">{t("courseAnalytics.title")}</h1>
      <p className="mt-1 text-slate">{t("courseAnalytics.subtitle")}</p>

      {!hasData ? (
        <Card className="mt-6 p-10 text-center">
          <Users className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("analytics.noData")}</p>
        </Card>
      ) : (
        <div className="mt-6 flex flex-col gap-6">
          <Card className="p-5">
            <h3 className="font-display text-lg font-extrabold text-ink">{t("courseAnalytics.classTrend")}</h3>
            <p className="mt-1 text-sm text-slate">{t("courseAnalytics.classTrendHint")}</p>
            <div className="mt-4">
              <ProgressLineChart
                points={data.classProgressOverTime.map((p) => ({ label: p.examTitle, value: p.averagePercent }))}
              />
            </div>
          </Card>

          <Card className="p-5">
            <h3 className="font-display text-lg font-extrabold text-ink">{t("courseAnalytics.weakestTopics")}</h3>
            <p className="mt-1 text-sm text-slate">{t("courseAnalytics.weakestTopicsHint")}</p>
            <div className="mt-4">
              <WeaknessBarList
                items={data.weakestTopics.map((topic) => ({
                  label: topic.examTitle,
                  value: topic.averagePercent,
                  sublabel: t("analytics.itemsCount", { count: topic.attemptsCount }),
                }))}
              />
            </div>
          </Card>

          <Card className="p-5">
            <h3 className="font-display text-lg font-extrabold text-ink">{t("courseAnalytics.studentBreakdown")}</h3>
            <p className="mt-1 text-sm text-slate">{t("courseAnalytics.studentBreakdownHint")}</p>
            <div className="mt-4 space-y-2">
              {data.studentBreakdown.map((s) => (
                <button
                  key={s.studentId}
                  onClick={() => setSelectedStudent({ id: s.studentId, name: s.studentName })}
                  className="flex w-full flex-wrap items-center justify-between gap-2 rounded-xl bg-ink/5 p-4 text-start transition-colors hover:bg-ink/10"
                >
                  <div>
                    <p className="font-bold text-ink">{s.studentName}</p>
                    <p className="text-xs text-slate">{t("analytics.itemsCount", { count: s.itemsCount })}</p>
                  </div>
                  <Badge tone={performanceTone(s.averagePercent)}>{s.averagePercent}%</Badge>
                </button>
              ))}
            </div>
          </Card>
        </div>
      )}

      {selectedStudent && (
        <StudentDrilldownModal
          courseId={id}
          studentId={selectedStudent.id}
          studentName={selectedStudent.name}
          onClose={() => setSelectedStudent(null)}
        />
      )}
    </div>
  );
}
