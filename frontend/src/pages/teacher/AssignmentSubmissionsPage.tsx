import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { FileText } from "lucide-react";
import { fetchAssignmentSubmissions, gradeAssignmentSubmission } from "../../lib/api/assignments";
import { getApiErrorMessage } from "../../lib/api/client";
import type { AssignmentSubmissionItem } from "../../types/assignment";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Spinner } from "../../components/ui/Spinner";

const statusTone = { Submitted: "neutral", Late: "warning", Graded: "success" } as const;

function SubmissionRow({ submission, onGraded }: { submission: AssignmentSubmissionItem; onGraded: () => void }) {
  const { t, i18n } = useTranslation();
  const [marks, setMarks] = useState(submission.marks?.toString() ?? "");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleGrade = async () => {
    setError(null);
    setIsSubmitting(true);
    try {
      await gradeAssignmentSubmission(submission.submissionId, Number(marks));
      onGraded();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Card className="p-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <p className="font-bold text-ink">{submission.studentName}</p>
          <p className="text-sm text-slate">
            {t("teacherSubmissions.submittedAt", {
              date: new Date(submission.submittedAt).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US"),
            })}
          </p>
          {submission.fileUrl && (
            <a href={submission.fileUrl} target="_blank" rel="noreferrer" className="mt-1 inline-block text-sm font-bold text-ink underline">
              {t("teacherSubmissions.viewFile")}
            </a>
          )}
        </div>
        <Badge tone={statusTone[submission.status]}>{t(`submissionStatuses.${submission.status}`)}</Badge>
      </div>

      <div className="mt-3 flex items-end gap-2">
        <Input label={t("teacherSubmissions.grade")} name="grade" type="number" min={0} value={marks} onChange={(e) => setMarks(e.target.value)} className="w-28" />
        <Button size="sm" isLoading={isSubmitting} onClick={handleGrade}>
          {submission.status === "Graded" ? t("teacherSubmissions.updateGrade") : t("teacherSubmissions.saveGrade")}
        </Button>
      </div>
      {error && <p className="mt-2 text-sm text-clay">{error}</p>}
    </Card>
  );
}

export function AssignmentSubmissionsPage() {
  const { t } = useTranslation();
  const { assignmentId } = useParams<{ assignmentId: string }>();
  const [submissions, setSubmissions] = useState<AssignmentSubmissionItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  const load = () => {
    if (!assignmentId) return;
    fetchAssignmentSubmissions(Number(assignmentId))
      .then(setSubmissions)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, [assignmentId]); // eslint-disable-line react-hooks/exhaustive-deps

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-2xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("teacherSubmissions.title")}</h1>

      {submissions.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <FileText className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("teacherSubmissions.empty")}</p>
        </Card>
      ) : (
        <div className="mt-6 space-y-3">
          {submissions.map((s) => (
            <SubmissionRow key={s.submissionId} submission={s} onGraded={load} />
          ))}
        </div>
      )}
    </div>
  );
}
