import { type FormEvent, useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ClipboardList, CheckCircle2 } from "lucide-react";
import { fetchCourseAssignments, fetchMySubmission, submitAssignment } from "../../lib/api/assignments";
import { getApiErrorMessage } from "../../lib/api/client";
import type { CourseAssignment, MySubmission } from "../../types/assignment";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Textarea } from "../../components/ui/Textarea";
import { Spinner } from "../../components/ui/Spinner";
import { FileUploadField } from "../../components/FileUploadField";

const statusTone = { Submitted: "neutral", Late: "warning", Graded: "success" } as const;

function AssignmentCard({ assignment }: { assignment: CourseAssignment }) {
  const { t, i18n } = useTranslation();
  const [submission, setSubmission] = useState<MySubmission | null>(null);
  const [answerText, setAnswerText] = useState("");
  const [fileUrl, setFileUrl] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const load = () => {
    setIsLoading(true);
    fetchMySubmission(assignment.id)
      .then(setSubmission)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, [assignment.id]); // eslint-disable-line react-hooks/exhaustive-deps

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await submitAssignment(assignment.id, fileUrl || undefined, answerText || undefined);
      load();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  const isPastDue = new Date() > new Date(assignment.dueDate);

  return (
    <Card className="p-5">
      <div className="flex items-start justify-between">
        <div>
          <h3 className="font-display text-lg font-bold text-ink">{assignment.title}</h3>
          <p className="mt-1 text-sm text-slate">
            {t("assignments.dueDate", { date: new Date(assignment.dueDate).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US") })}
            {assignment.maxMarks && ` · ${t("courseExams.marks", { count: assignment.maxMarks })}`}
          </p>
        </div>
        {submission && <Badge tone={statusTone[submission.status]}>{t(`submissionStatuses.${submission.status}`)}</Badge>}
      </div>

      {isLoading ? (
        <div className="mt-4 flex justify-center">
          <Spinner className="h-5 w-5" />
        </div>
      ) : submission ? (
        <div className="mt-4 space-y-2">
          {submission.answerText && <p className="rounded-lg bg-ink/5 p-3 text-sm text-ink/80">{submission.answerText}</p>}
          {submission.fileUrl && (
            <a href={submission.fileUrl} target="_blank" rel="noreferrer" className="text-sm font-bold text-ink underline">
              {t("assignments.submittedFile")}
            </a>
          )}
          {submission.status === "Graded" ? (
            <div className="flex items-center gap-2 rounded-lg bg-pine-light p-3 text-pine">
              <CheckCircle2 className="h-5 w-5" />
              <span className="font-bold">
                {t("assignments.grade", { marks: submission.marks, maxMarks: assignment.maxMarks ?? "-" })}
              </span>
            </div>
          ) : (
            <p className="text-sm text-marker-dark">{t("assignments.awaitingGrading")}</p>
          )}
          {submission.teacherFeedback && <p className="rounded-lg bg-ink/5 p-3 text-sm text-ink/80">{submission.teacherFeedback}</p>}
        </div>
      ) : isPastDue ? (
        <p className="mt-4 text-sm text-clay">{t("assignments.pastDue")}</p>
      ) : (
        <form onSubmit={handleSubmit} className="mt-4 flex flex-col gap-3">
          <Textarea placeholder={t("assignments.answerPlaceholder")} value={answerText} onChange={(e) => setAnswerText(e.target.value)} />
          <FileUploadField label={t("assignments.fileLabel")} purpose="assignment-submission" accept="*/*" value={fileUrl} onChange={setFileUrl} />
          {error && <p className="text-sm text-clay">{error}</p>}
          <Button type="submit" size="sm" isLoading={isSubmitting} className="self-start">
            {t("assignments.submit")}
          </Button>
        </form>
      )}
    </Card>
  );
}

export function CourseAssignmentsPage() {
  const { t } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();
  const [assignments, setAssignments] = useState<CourseAssignment[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    if (!courseId) return;
    fetchCourseAssignments(Number(courseId))
      .then(setAssignments)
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
    <div className="mx-auto max-w-2xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("assignments.title")}</h1>

      {assignments.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <ClipboardList className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("assignments.empty")}</p>
        </Card>
      ) : (
        <div className="mt-6 space-y-3">
          {assignments.map((a) => (
            <AssignmentCard key={a.id} assignment={a} />
          ))}
        </div>
      )}
    </div>
  );
}
