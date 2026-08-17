import { useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Clock, FileText } from "lucide-react";
import { fetchCourseExams } from "../../lib/api/exams";
import type { CourseExam } from "../../types/exam";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Badge } from "../../components/ui/Badge";
import { Spinner } from "../../components/ui/Spinner";

function getExamAvailability(exam: CourseExam) {
  const now = new Date();
  if (exam.startDate && now < new Date(exam.startDate)) return "notStarted";
  if (exam.endDate && now > new Date(exam.endDate)) return "ended";
  return "open";
}

export function CourseExamsPage() {
  const { t } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();
  const navigate = useNavigate();
  const [exams, setExams] = useState<CourseExam[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    if (!courseId) return;
    fetchCourseExams(Number(courseId))
      .then(setExams)
      .finally(() => setIsLoading(false));
  }, [courseId]);

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("courseExams.title")}</h1>

      {exams.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <FileText className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("courseExams.empty")}</p>
        </Card>
      ) : (
        <div className="mt-6 space-y-3">
          {exams.map((exam) => {
            const availability = getExamAvailability(exam);
            const alreadyDone = exam.myAttemptStatus === "Submitted" || exam.myAttemptStatus === "Graded";

            return (
              <Card key={exam.examId} className="flex flex-wrap items-center justify-between gap-3 p-5">
                <div>
                  <h3 className="font-display text-lg font-bold text-ink">{exam.title}</h3>
                  <p className="mt-1 flex items-center gap-1.5 text-sm text-slate">
                    <Clock className="h-4 w-4" />
                    {t("courseExams.minutes", { count: exam.durationMinutes })}
                    {exam.totalMarks && ` · ${t("courseExams.marks", { count: exam.totalMarks })}`}
                  </p>
                </div>

                {alreadyDone ? (
                  <div className="flex flex-col items-end gap-2">
                    <Badge tone={exam.myAttemptStatus === "Graded" ? "success" : "warning"}>
                      {exam.myAttemptStatus === "Graded" ? t("courseExams.result", { score: exam.myScore }) : t("courseExams.awaitingGrading")}
                    </Badge>
                    <Button size="sm" variant="ghost" onClick={() => navigate(`/dashboard/attempts/${exam.myAttemptId}/result`)}>
                      {t("courseExams.viewResult")}
                    </Button>
                  </div>
                ) : exam.myAttemptId ? (
                  <Badge tone="warning">{t("courseExams.inProgress")}</Badge>
                ) : availability === "notStarted" ? (
                  <Badge tone="neutral">{t("courseExams.notStartedYet")}</Badge>
                ) : availability === "ended" ? (
                  <Badge tone="danger">{t("courseExams.timeUp")}</Badge>
                ) : (
                  <Link to={`/dashboard/exams/${exam.examId}/take`}>
                    <Button size="sm">{t("courseExams.startExam")}</Button>
                  </Link>
                )}
              </Card>
            );
          })}
        </div>
      )}
    </div>
  );
}
