import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ClipboardCheck, AlertTriangle } from "lucide-react";
import { fetchAttemptsForGrading } from "../../lib/api/exams";
import type { AttemptForGrading } from "../../types/exam";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";

export function ExamGradingListPage() {
  const { t, i18n } = useTranslation();
  const { examId } = useParams<{ examId: string }>();
  const [attempts, setAttempts] = useState<AttemptForGrading[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    if (!examId) return;
    fetchAttemptsForGrading(Number(examId))
      .then(setAttempts)
      .finally(() => setIsLoading(false));
  }, [examId]);

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("examGrading.title")}</h1>

      {attempts.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <ClipboardCheck className="mx-auto h-10 w-10 text-pine" />
          <p className="mt-4 font-bold text-ink">{t("examGrading.empty")}</p>
        </Card>
      ) : (
        <div className="mt-6 space-y-2">
          {attempts.map((a) => (
            <Card key={a.attemptId} className="flex flex-wrap items-center justify-between gap-3 p-4">
              <div>
                <p className="font-bold text-ink">{a.studentName}</p>
                <p className="text-sm text-slate">
                  {t("teacherSubmissions.submittedAt", {
                    date: new Date(a.submittedAt).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US"),
                  })}
                </p>
                {a.tabSwitchCount > 0 && (
                  <p className="mt-1 flex items-center gap-1 text-xs font-bold text-clay">
                    <AlertTriangle className="h-3.5 w-3.5" />
                    {t("examGrading.tabSwitchCount", { count: a.tabSwitchCount })}
                  </p>
                )}
              </div>
              <div className="flex items-center gap-3">
                <Badge tone="warning">{t("examGrading.pendingQuestions", { count: a.pendingAnswersCount })}</Badge>
                <Link to={`/dashboard/attempts/${a.attemptId}/grade`}>
                  <Button size="sm">{t("examGrading.grade")}</Button>
                </Link>
              </div>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
