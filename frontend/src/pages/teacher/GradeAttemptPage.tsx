import { useEffect, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { CheckCircle2, AlertTriangle } from "lucide-react";
import { fetchExamAttemptResult, gradeEssayAnswer } from "../../lib/api/exams";
import { getApiErrorMessage } from "../../lib/api/client";
import type { ExamAttemptResult } from "../../types/exam";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Textarea } from "../../components/ui/Textarea";
import { Spinner } from "../../components/ui/Spinner";

function GradableAnswerCard({
  answer,
  onGraded,
}: {
  answer: ExamAttemptResult["answers"][number];
  onGraded: () => void;
}) {
  const { t } = useTranslation();
  const [marks, setMarks] = useState(answer.obtainedMarks?.toString() ?? "");
  const [feedback, setFeedback] = useState(answer.teacherFeedback ?? "");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const isGraded = answer.obtainedMarks !== null;

  const handleSave = async () => {
    setError(null);
    setIsSubmitting(true);
    try {
      await gradeEssayAnswer(answer.answerId, Number(marks), feedback || undefined);
      onGraded();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Card className="p-5">
      <div className="flex items-start justify-between gap-4">
        <p className="font-bold text-ink">{answer.questionText}</p>
        {isGraded && <CheckCircle2 className="h-5 w-5 shrink-0 text-pine" />}
      </div>

      {answer.answerText && <p className="mt-3 rounded-lg bg-ink/5 p-3 text-ink/80">{answer.answerText}</p>}
      {answer.uploadedFileUrl && (
        <a href={answer.uploadedFileUrl} target="_blank" rel="noreferrer" className="mt-2 inline-block text-sm font-bold text-ink underline">
          {t("gradeAttempt.viewUploadedFile")}
        </a>
      )}

      <div className="mt-4 grid grid-cols-1 gap-3 sm:grid-cols-[120px_1fr]">
        <Input
          label={t("gradeAttempt.gradeOf", { max: answer.marks })} name="gradeOf"
          type="number"
          min={0}
          max={answer.marks}
          step={0.5}
          value={marks}
          onChange={(e) => setMarks(e.target.value)}
        />
        <Textarea label={t("gradeAttempt.feedbackLabel")} name="feedbackLabel" value={feedback} onChange={(e) => setFeedback(e.target.value)} className="min-h-12" />
      </div>

      {error && <p className="mt-2 text-sm text-clay">{error}</p>}

      <Button size="sm" className="mt-3" isLoading={isSubmitting} onClick={handleSave}>
        {isGraded ? t("teacherSubmissions.updateGrade") : t("teacherSubmissions.saveGrade")}
      </Button>
    </Card>
  );
}

export function GradeAttemptPage() {
  const { t } = useTranslation();
  const { attemptId } = useParams<{ attemptId: string }>();
  const navigate = useNavigate();
  const [result, setResult] = useState<ExamAttemptResult | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  const load = () => {
    if (!attemptId) return;
    fetchExamAttemptResult(Number(attemptId))
      .then(setResult)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, [attemptId]); // eslint-disable-line react-hooks/exhaustive-deps

  if (isLoading || !result) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  const pendingAnswers = result.answers.filter((a) => a.obtainedMarks === null);
  const gradedAnswers = result.answers.filter((a) => a.obtainedMarks !== null);

  return (
    <div className="mx-auto max-w-2xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{result.examTitle}</h1>
      <p className="mt-1 text-slate">
        {t("gradeAttempt.currentScore", { score: result.totalScore ?? 0, max: result.maxScore })}
      </p>
      {result.tabSwitchCount > 0 && (
        <p className="mt-2 flex items-center gap-1.5 text-sm font-bold text-clay">
          <AlertTriangle className="h-4 w-4" />
          {t("examGrading.tabSwitchCount", { count: result.tabSwitchCount })}
        </p>
      )}

      {pendingAnswers.length > 0 && (
        <div className="mt-6">
          <h2 className="mb-3 font-display text-lg font-bold text-ink">{t("gradeAttempt.needsGrading")}</h2>
          <div className="space-y-3">
            {pendingAnswers.map((a) => (
              <GradableAnswerCard key={a.answerId} answer={a} onGraded={load} />
            ))}
          </div>
        </div>
      )}

      {gradedAnswers.length > 0 && (
        <div className="mt-8">
          <h2 className="mb-3 font-display text-lg font-bold text-ink">{t("gradeAttempt.alreadyGraded")}</h2>
          <div className="space-y-3">
            {gradedAnswers.map((a) => (
              <GradableAnswerCard key={a.answerId} answer={a} onGraded={load} />
            ))}
          </div>
        </div>
      )}

      {pendingAnswers.length === 0 && (
        <Button className="mt-6" variant="ghost" onClick={() => navigate(-1)}>
          {t("lessonWatch.back")}
        </Button>
      )}
    </div>
  );
}
