import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { CheckCircle2, Circle, XCircle } from "lucide-react";
import { fetchExamAttemptResult } from "../../lib/api/exams";
import type { ExamAttemptResult } from "../../types/exam";
import { Card } from "../../components/ui/Card";
import { Spinner } from "../../components/ui/Spinner";

export function ExamResultPage() {
  const { t } = useTranslation();
  const { attemptId } = useParams<{ attemptId: string }>();
  const [result, setResult] = useState<ExamAttemptResult | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    if (!attemptId) return;
    fetchExamAttemptResult(Number(attemptId))
      .then(setResult)
      .finally(() => setIsLoading(false));
  }, [attemptId]);

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  if (!result) {
    return <p className="py-20 text-center text-slate">{t("examResult.noResult")}</p>;
  }

  const isFullyGraded = result.status === "Graded";

  return (
    <div className="mx-auto max-w-2xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{result.examTitle}</h1>

      <Card className="mt-6 p-8 text-center">
        <p className="text-sm text-slate">{t("examResult.result")}</p>
        {isFullyGraded ? (
          <p className="mt-1 font-display text-4xl font-black text-ink">
            {result.totalScore} <span className="text-2xl text-slate">/ {result.maxScore}</span>
          </p>
        ) : (
          <p className="mt-2 font-bold text-marker-dark">{t("examResult.awaitingGrading")}</p>
        )}
      </Card>

      <div className="mt-6 space-y-3">
        {result.answers.map((answer, index) => (
          <Card key={answer.questionId} className="p-5">
            <div className="flex items-start justify-between gap-4">
              <p className="font-bold text-ink">
                {index + 1}. {answer.questionText}
              </p>
              {answer.isCorrect === true && <CheckCircle2 className="h-5 w-5 shrink-0 text-pine" />}
              {answer.isCorrect === false && <XCircle className="h-5 w-5 shrink-0 text-clay" />}
              {answer.isCorrect === null && <Circle className="h-5 w-5 shrink-0 text-slate/40" />}
            </div>
            <p className="mt-2 text-sm text-slate">
              {answer.obtainedMarks !== null
                ? t("examResult.marksOf", { obtained: answer.obtainedMarks, max: answer.marks })
                : t("examResult.pendingGrading")}
            </p>
            {answer.teacherFeedback && (
              <p className="mt-2 rounded-lg bg-ink/5 p-3 text-sm text-ink/80">{answer.teacherFeedback}</p>
            )}
          </Card>
        ))}
      </div>
    </div>
  );
}
