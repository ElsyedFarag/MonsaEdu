import { type FormEvent, useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import clsx from "clsx";
import { Plus, Radio, Lock, PlayCircle, FileText, Clock, Pencil, Trash2, Paperclip, Award, X, UserCheck, BarChart3, Sparkles, Check } from "lucide-react";
import {
  addLessonFile,
  createLesson,
  deleteCourse,
  deleteLesson,
  deleteLessonFile,
  fetchLessonForEdit,
  updateCourse,
  updateLesson,
} from "../../lib/api/teacherCourses";
import { fetchGrades, fetchSubjects } from "../../lib/api/lookups";
import { createAssignment, fetchCourseAssignments } from "../../lib/api/assignments";
import { createLiveSession, endLiveSession, fetchCourseLiveSessions, startLiveSession } from "../../lib/api/liveSessions";
import { fetchLiveSessionRoster, markAttendance } from "../../lib/api/attendance";
import { fetchCourseById } from "../../lib/api/courses";
import { fetchCourseExams, generateExamQuestions, saveGeneratedQuestions } from "../../lib/api/exams";
import { fetchCourseCertificates, issueCertificate, revokeCertificate } from "../../lib/api/certificates";
import { getApiErrorMessage } from "../../lib/api/client";
import { FileUploadField } from "../../components/FileUploadField";
import type { CourseDetails, Grade, LessonFile as LessonFileType, LessonSummary, Subject } from "../../types/course";
import type { CourseAssignment } from "../../types/assignment";
import type { CourseLiveSession } from "../../types/liveSession";
import type { AttendanceStatus, RosterEntry } from "../../types/attendance";
import type { CourseExam, GeneratedQuestion } from "../../types/exam";
import type { CourseCertificates } from "../../types/certificate";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Textarea } from "../../components/ui/Textarea";
import { Modal } from "../../components/ui/Modal";
import { Spinner } from "../../components/ui/Spinner";

type Tab = "lessons" | "assignments" | "live" | "exams" | "certificates";

const tabs: { key: Tab; labelKey: string }[] = [
  { key: "lessons", labelKey: "courseManage.tabLessons" },
  { key: "assignments", labelKey: "courseManage.tabAssignments" },
  { key: "live", labelKey: "courseManage.tabLive" },
  { key: "exams", labelKey: "courseManage.tabExams" },
  { key: "certificates", labelKey: "courseManage.tabCertificates" },
];

function EditCourseModal({ course, onClose, onSaved }: { course: CourseDetails; onClose: () => void; onSaved: () => void }) {
  const { t } = useTranslation();
  const [grades, setGrades] = useState<Grade[]>([]);
  const [subjects, setSubjects] = useState<Subject[]>([]);
  const [gradeId, setGradeId] = useState(String(course.gradeId));
  const [subjectId, setSubjectId] = useState(String(course.subjectId));
  const [title, setTitle] = useState(course.title);
  const [description, setDescription] = useState(course.description ?? "");
  const [coverImageUrl, setCoverImageUrl] = useState(course.coverImageUrl ?? "");
  const [price, setPrice] = useState(String(course.price));
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    fetchGrades().then(setGrades);
  }, []);

  useEffect(() => {
    if (gradeId) fetchSubjects(Number(gradeId)).then(setSubjects);
  }, [gradeId]);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await updateCourse(course.id, {
        subjectId: Number(subjectId),
        gradeId: Number(gradeId),
        title,
        description: description || undefined,
        coverImageUrl: coverImageUrl || undefined,
        price: Number(price),
      });
      onSaved();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal title={t("courseManage.editCourseTitle")} onClose={onClose}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <Input label={t("teacherCourses.courseTitle")} name="courseTitle" value={title} onChange={(e) => setTitle(e.target.value)} required />
        <Textarea label={t("teacherCourses.description")} name="description" value={description} onChange={(e) => setDescription(e.target.value)} />
        <FileUploadField
          label={t("courseManage.coverImageOptional")}
          purpose="course-cover"
          accept="image/*"
          value={coverImageUrl}
          onChange={setCoverImageUrl}
        />
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <Select label={t("teacherCourses.grade")} name="grade" value={gradeId} onChange={(e) => setGradeId(e.target.value)} required>
            {grades.map((g) => (
              <option key={g.id} value={g.id}>
                {g.name}
              </option>
            ))}
          </Select>
          <Select label={t("teacherCourses.subject")} name="subject" value={subjectId} onChange={(e) => setSubjectId(e.target.value)} required>
            {subjects.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </Select>
        </div>
        <Input label={t("teacherCourses.price")} name="price" type="number" min={0} value={price} onChange={(e) => setPrice(e.target.value)} required />
        {error && <p className="text-sm text-clay">{error}</p>}
        <Button type="submit" isLoading={isSubmitting}>
          {t("courseManage.saveChanges")}
        </Button>
      </form>
    </Modal>
  );
}

function LessonFormModal({
  courseId,
  subjectId,
  nextOrder,
  lesson,
  onClose,
  onSaved,
}: {
  courseId: number;
  subjectId: number;
  nextOrder: number;
  lesson: LessonSummary | null;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation();
  const [title, setTitle] = useState(lesson?.title ?? "");
  const [videoUrl, setVideoUrl] = useState("");
  const [durationMinutes, setDurationMinutes] = useState(lesson?.durationSeconds ? String(Math.round(lesson.durationSeconds / 60)) : "");
  const [isFreePreview, setIsFreePreview] = useState(lesson?.isFreePreview ?? false);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isLoadingDetails, setIsLoadingDetails] = useState(Boolean(lesson));
  const [files, setFiles] = useState<LessonFileType[]>([]);
  const [newFileUrl, setNewFileUrl] = useState("");
  const [newFileName, setNewFileName] = useState("");
  const [fileError, setFileError] = useState<string | null>(null);
  const [isAddingFile, setIsAddingFile] = useState(false);
  const [showGenerateQuestions, setShowGenerateQuestions] = useState(false);

  // في وضع التعديل، رابط الفيديو والمرفقات مش موجودين في بيانات المادة العامة (عشان محدش يقدر يوصلهم من غير اشتراك)
  // فبنجيبهم من Endpoint خاص بالمدرس المالك بس
  useEffect(() => {
    if (!lesson) return;
    fetchLessonForEdit(lesson.id)
      .then((details) => {
        setVideoUrl(details.videoUrl ?? "");
        setFiles(details.files);
      })
      .finally(() => setIsLoadingDetails(false));
  }, [lesson]);

  const handleAddFile = async () => {
    if (!lesson || !newFileUrl) return;
    setFileError(null);
    setIsAddingFile(true);
    try {
      const id = await addLessonFile(lesson.id, { fileUrl: newFileUrl, fileName: newFileName || undefined });
      setFiles((prev) => [...prev, { id, fileUrl: newFileUrl, fileName: newFileName || null, fileType: null }]);
      setNewFileUrl("");
      setNewFileName("");
    } catch (err) {
      setFileError(getApiErrorMessage(err));
    } finally {
      setIsAddingFile(false);
    }
  };

  const handleDeleteFile = async (fileId: number) => {
    await deleteLessonFile(fileId);
    setFiles((prev) => prev.filter((f) => f.id !== fileId));
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      if (lesson) {
        await updateLesson(lesson.id, {
          title,
          videoUrl: videoUrl || undefined,
          durationSeconds: durationMinutes ? Number(durationMinutes) * 60 : undefined,
          orderIndex: lesson.orderIndex,
          isFreePreview,
        });
      } else {
        await createLesson({
          courseId,
          title,
          videoUrl: videoUrl || undefined,
          durationSeconds: durationMinutes ? Number(durationMinutes) * 60 : undefined,
          orderIndex: nextOrder,
          isFreePreview,
        });
      }
      onSaved();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal title={lesson ? t("courseManage.editLesson") : t("courseManage.addNewLesson")} onClose={onClose}>
      {isLoadingDetails ? (
        <div className="flex justify-center py-8">
          <Spinner />
        </div>
      ) : (
        <form onSubmit={handleSubmit} className="flex flex-col gap-4">
          <Input label={t("courseManage.lessonTitle")} name="lessonTitle" value={title} onChange={(e) => setTitle(e.target.value)} required />
          <FileUploadField label={t("courseManage.uploadLessonVideo")} purpose="lesson-video" accept="video/*" value={videoUrl} onChange={setVideoUrl} />
          <Input
            label={t("courseManage.orPasteExternalVideoLink")} name="orPasteExternalVideoLink"
            value={videoUrl}
            onChange={(e) => setVideoUrl(e.target.value)}
            placeholder="https://..."
          />
          <Input label={t("courseManage.videoDurationMinutes")} name="videoDurationMinutes" type="number" min={0} value={durationMinutes} onChange={(e) => setDurationMinutes(e.target.value)} />
          <label className="flex items-center gap-2 text-sm font-bold text-ink">
            <input type="checkbox" checked={isFreePreview} onChange={(e) => setIsFreePreview(e.target.checked)} className="h-4 w-4 accent-ink" />
            {t("courseManage.freePreviewLabel")}
          </label>
          {error && <p className="text-sm text-clay">{error}</p>}
          <Button type="submit" isLoading={isSubmitting}>
            {lesson ? t("courseManage.saveChanges") : t("courseManage.addLesson")}
          </Button>

          <div className="mt-2 border-t border-ink/10 pt-4">
            <p className="mb-2 flex items-center gap-1.5 text-sm font-bold text-ink">
              <Paperclip className="h-4 w-4" />
              {t("courseManage.lessonAttachments")}
            </p>
            {!lesson ? (
              <p className="text-sm text-slate">{t("courseManage.saveLessonFirst")}</p>
            ) : (
              <>
                {files.length > 0 && (
                  <ul className="mb-3 space-y-1.5">
                    {files.map((f) => (
                      <li key={f.id} className="flex items-center justify-between gap-2 rounded-lg bg-ink/5 px-3 py-2 text-sm">
                        <a href={f.fileUrl} target="_blank" rel="noreferrer" className="truncate font-bold text-ink underline decoration-marker decoration-2">
                          {f.fileName || f.fileUrl}
                        </a>
                        <button
                          type="button"
                          onClick={() => handleDeleteFile(f.id)}
                          className="shrink-0 rounded p-1 text-slate hover:bg-clay/10 hover:text-clay"
                        >
                          <Trash2 className="h-4 w-4" />
                        </button>
                      </li>
                    ))}
                  </ul>
                )}
                <FileUploadField label={t("courseManage.uploadAttachedFile")} purpose="lesson-file" accept="*/*" value={newFileUrl} onChange={setNewFileUrl} />
                <div className="mt-2 flex flex-col gap-2 sm:flex-row">
                  <Input placeholder={t("courseManage.orPasteExternalFileLink")} value={newFileUrl} onChange={(e) => setNewFileUrl(e.target.value)} className="flex-1" />
                  <Input placeholder={t("courseManage.fileNameOptional")} value={newFileName} onChange={(e) => setNewFileName(e.target.value)} className="flex-1" />
                  <Button type="button" size="sm" variant="ghost" isLoading={isAddingFile} onClick={() => handleAddFile()} disabled={!newFileUrl}>
                    {t("courseManage.add")}
                  </Button>
                </div>
                {fileError && <p className="mt-1 text-sm text-clay">{fileError}</p>}

                <div className="mt-4 border-t border-ink/10 pt-4">
                  <Button type="button" variant="ghost" size="sm" onClick={() => setShowGenerateQuestions(true)}>
                    <Sparkles className="h-4 w-4" />
                    {t("aiFeatures.generateQuestionsButton")}
                  </Button>
                </div>
              </>
            )}
          </div>
        </form>
      )}
      {showGenerateQuestions && lesson && (
        <GenerateQuestionsModal
          lessonId={lesson.id}
          subjectId={subjectId}
          onClose={() => setShowGenerateQuestions(false)}
          onSaved={() => {}}
        />
      )}
    </Modal>
  );
}

function GenerateQuestionsModal({ lessonId, subjectId, onClose, onSaved }: { lessonId: number; subjectId: number; onClose: () => void; onSaved: () => void }) {
  const { t } = useTranslation();
  const [step, setStep] = useState<"form" | "review">("form");
  const [questionCount, setQuestionCount] = useState("5");
  const [questionType, setQuestionType] = useState<"MCQ" | "TrueFalse">("MCQ");
  const [difficulty, setDifficulty] = useState<"Easy" | "Medium" | "Hard">("Medium");
  const [extraInstructions, setExtraInstructions] = useState("");
  const [questions, setQuestions] = useState<GeneratedQuestion[]>([]);
  const [selected, setSelected] = useState<Set<number>>(new Set());
  const [error, setError] = useState<string | null>(null);
  const [isGenerating, setIsGenerating] = useState(false);
  const [isSaving, setIsSaving] = useState(false);

  const handleGenerate = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsGenerating(true);
    try {
      const result = await generateExamQuestions(lessonId, {
        questionCount: Number(questionCount),
        questionType,
        difficulty,
        extraInstructions: extraInstructions.trim() || undefined,
      });
      if (!result.isAvailable) {
        setError(t("aiFeatures.notAvailable"));
        return;
      }
      if (result.questions.length === 0) {
        setError(t("aiFeatures.noQuestionsGenerated"));
        return;
      }
      setQuestions(result.questions);
      setSelected(new Set(result.questions.map((_, i) => i)));
      setStep("review");
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsGenerating(false);
    }
  };

  const handleSave = async () => {
    setError(null);
    setIsSaving(true);
    try {
      const toSave = questions.filter((_, i) => selected.has(i));
      await saveGeneratedQuestions(subjectId, toSave);
      onSaved();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const toggle = (index: number) =>
    setSelected((prev) => {
      const next = new Set(prev);
      if (next.has(index)) next.delete(index);
      else next.add(index);
      return next;
    });

  return (
    <Modal title={t("aiFeatures.generateQuestionsTitle")} onClose={onClose}>
      {step === "form" ? (
        <form onSubmit={handleGenerate} className="flex flex-col gap-4">
          <p className="text-sm text-slate">{t("aiFeatures.generateQuestionsHint")}</p>
          <Input label={t("aiFeatures.questionCount")} name="questionCount" type="number" min={1} max={20} value={questionCount} onChange={(e) => setQuestionCount(e.target.value)} required />
          <Select label={t("createExam.questionType")} name="questionType" value={questionType} onChange={(e) => setQuestionType(e.target.value as "MCQ" | "TrueFalse")}>
            <option value="MCQ">{t("questionTypes.MCQ")}</option>
            <option value="TrueFalse">{t("questionTypes.TrueFalse")}</option>
          </Select>
          <Select label={t("aiFeatures.difficulty")} name="difficulty" value={difficulty} onChange={(e) => setDifficulty(e.target.value as "Easy" | "Medium" | "Hard")}>
            <option value="Easy">{t("difficulty.Easy")}</option>
            <option value="Medium">{t("difficulty.Medium")}</option>
            <option value="Hard">{t("difficulty.Hard")}</option>
          </Select>
          <Textarea
            label={t("aiFeatures.extraInstructionsOptional")} name="extraInstructionsOptional"
            value={extraInstructions}
            onChange={(e) => setExtraInstructions(e.target.value)}
            placeholder={t("aiFeatures.extraInstructionsPlaceholder")}
          />
          {error && <p className="text-sm text-clay">{error}</p>}
          <Button type="submit" isLoading={isGenerating}>
            <Sparkles className="h-4 w-4" />
            {t("aiFeatures.generateButton")}
          </Button>
        </form>
      ) : (
        <div className="flex flex-col gap-4">
          <p className="text-sm text-slate">{t("aiFeatures.reviewHint")}</p>
          <div className="max-h-[50vh] space-y-2 overflow-y-auto">
            {questions.map((q, index) => (
              <Card key={index} className={clsx("p-3", !selected.has(index) && "opacity-50")}>
                <label className="flex items-start gap-2">
                  <input type="checkbox" className="mt-1 h-4 w-4 accent-ink" checked={selected.has(index)} onChange={() => toggle(index)} />
                  <div className="min-w-0 flex-1">
                    <p className="font-bold text-ink">{q.questionText}</p>
                    <ul className="mt-1.5 space-y-0.5">
                      {q.choices.map((c, ci) => (
                        <li key={ci} className={`text-sm ${c.isCorrect ? "font-bold text-pine" : "text-slate"}`}>
                          {c.isCorrect ? "✓ " : "· "}
                          {c.choiceText}
                        </li>
                      ))}
                    </ul>
                  </div>
                </label>
              </Card>
            ))}
          </div>
          {error && <p className="text-sm text-clay">{error}</p>}
          <div className="flex gap-2">
            <Button variant="ghost" onClick={() => setStep("form")} type="button">
              {t("aiFeatures.backToForm")}
            </Button>
            <Button className="flex-1" isLoading={isSaving} disabled={selected.size === 0} onClick={handleSave} type="button">
              <Check className="h-4 w-4" />
              {t("aiFeatures.saveSelected", { count: selected.size })}
            </Button>
          </div>
        </div>
      )}
    </Modal>
  );
}

function AddAssignmentModal({ courseId, onClose, onCreated }: { courseId: number; onClose: () => void; onCreated: () => void }) {
  const { t } = useTranslation();
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [dueDate, setDueDate] = useState("");
  const [maxMarks, setMaxMarks] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await createAssignment({
        courseId,
        title,
        description: description || undefined,
        dueDate: new Date(dueDate).toISOString(),
        maxMarks: maxMarks ? Number(maxMarks) : undefined,
      });
      onCreated();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal title={t("courseManage.addNewAssignment")} onClose={onClose}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <Input label={t("courseManage.assignmentTitle")} name="assignmentTitle" value={title} onChange={(e) => setTitle(e.target.value)} required />
        <Textarea label={t("teacherCourses.description")} name="description2" value={description} onChange={(e) => setDescription(e.target.value)} />
        <Input label={t("courseManage.dueDate")} name="dueDate" type="datetime-local" value={dueDate} onChange={(e) => setDueDate(e.target.value)} required />
        <Input label={t("courseManage.maxMarks")} name="maxMarks" type="number" min={0} value={maxMarks} onChange={(e) => setMaxMarks(e.target.value)} />
        {error && <p className="text-sm text-clay">{error}</p>}
        <Button type="submit" isLoading={isSubmitting}>
          {t("courseManage.addAssignment")}
        </Button>
      </form>
    </Modal>
  );
}

function AddLiveSessionModal({ courseId, onClose, onCreated }: { courseId: number; onClose: () => void; onCreated: () => void }) {
  const { t } = useTranslation();
  const [title, setTitle] = useState("");
  const [provider, setProvider] = useState("Zoom");
  const [meetingUrl, setMeetingUrl] = useState("");
  const [scheduledAt, setScheduledAt] = useState("");
  const [durationMinutes, setDurationMinutes] = useState("60");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await createLiveSession({
        courseId,
        title,
        provider,
        meetingUrl: meetingUrl || undefined,
        scheduledAt: new Date(scheduledAt).toISOString(),
        durationMinutes: durationMinutes ? Number(durationMinutes) : undefined,
      });
      onCreated();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal title={t("courseManage.scheduleLive")} onClose={onClose}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <Input label={t("courseManage.sessionTitle")} name="sessionTitle" value={title} onChange={(e) => setTitle(e.target.value)} required />
        <Input label={t("courseManage.provider")} name="provider" value={provider} onChange={(e) => setProvider(e.target.value)} required />
        <Input label={t("courseManage.meetingLink")} name="meetingLink" value={meetingUrl} onChange={(e) => setMeetingUrl(e.target.value)} placeholder="https://..." />
        <Input label={t("courseManage.scheduledAt")} name="scheduledAt" type="datetime-local" value={scheduledAt} onChange={(e) => setScheduledAt(e.target.value)} required />
        <Input label={t("createExam.durationMinutes")} name="durationMinutes" type="number" min={0} value={durationMinutes} onChange={(e) => setDurationMinutes(e.target.value)} />
        {error && <p className="text-sm text-clay">{error}</p>}
        <Button type="submit" isLoading={isSubmitting}>
          {t("courseManage.scheduleSession")}
        </Button>
      </form>
    </Modal>
  );
}

function AttendanceModal({ liveSessionId, sessionTitle, onClose }: { liveSessionId: number; sessionTitle: string; onClose: () => void }) {
  const { t, i18n } = useTranslation();
  const [roster, setRoster] = useState<RosterEntry[]>([]);
  const [statuses, setStatuses] = useState<Record<number, AttendanceStatus>>({});
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    fetchLiveSessionRoster(liveSessionId)
      .then((entries) => {
        setRoster(entries);
        const initial: Record<number, AttendanceStatus> = {};
        entries.forEach((e) => {
          // نقترح "حاضر" تلقائيًا لو الطالب دخل فعلًا للبث، والمدرس يقدر يعدّلها
          initial[e.studentId] = e.status ?? (e.joinedAt ? "Present" : "Absent");
        });
        setStatuses(initial);
      })
      .finally(() => setIsLoading(false));
  }, [liveSessionId]);

  const statusOptions: { value: AttendanceStatus; label: string; tone: "success" | "warning" | "danger" }[] = [
    { value: "Present", label: t("myAttendance.present"), tone: "success" },
    { value: "Late", label: t("myAttendance.late"), tone: "warning" },
    { value: "Absent", label: t("myAttendance.absent"), tone: "danger" },
  ];

  const handleSave = async () => {
    setError(null);
    setIsSaving(true);
    try {
      await markAttendance(
        liveSessionId,
        roster.map((r) => ({ studentId: r.studentId, status: statuses[r.studentId] ?? "Absent" }))
      );
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <Modal title={t("courseManage.recordAttendanceTitle", { session: sessionTitle })} onClose={onClose}>
      {isLoading ? (
        <div className="flex justify-center py-10">
          <Spinner className="h-6 w-6" />
        </div>
      ) : roster.length === 0 ? (
        <p className="py-6 text-center text-slate">{t("courseManage.noEnrolledStudents")}</p>
      ) : (
        <div className="flex flex-col gap-4">
          <div className="max-h-96 space-y-2 overflow-y-auto">
            {roster.map((entry) => (
              <div key={entry.studentId} className="flex flex-col gap-2 rounded-lg bg-ink/5 p-3 sm:flex-row sm:items-center sm:justify-between">
                <div className="min-w-0">
                  <p className="truncate font-bold text-ink">{entry.studentName}</p>
                  {entry.joinedAt && (
                    <p className="text-xs text-slate">
                      {t("courseManage.joinedAt", { time: new Date(entry.joinedAt).toLocaleTimeString(i18n.language === "ar" ? "ar-EG" : "en-US") })}
                    </p>
                  )}
                </div>
                <div className="flex flex-wrap gap-1.5">
                  {statusOptions.map((opt) => (
                    <button
                      key={opt.value}
                      type="button"
                      onClick={() => setStatuses((prev) => ({ ...prev, [entry.studentId]: opt.value }))}
                      className={clsx(
                        "rounded-full px-3 py-1 text-xs font-bold transition-colors",
                        statuses[entry.studentId] === opt.value
                          ? opt.tone === "success"
                            ? "bg-pine text-white"
                            : opt.tone === "warning"
                              ? "bg-marker-dark text-white"
                              : "bg-clay text-white"
                          : "bg-surface text-slate hover:bg-ink/5"
                      )}
                    >
                      {opt.label}
                    </button>
                  ))}
                </div>
              </div>
            ))}
          </div>
          {error && <p className="text-sm text-clay">{error}</p>}
          <Button onClick={handleSave} isLoading={isSaving}>
            {t("courseManage.saveAttendance")}
          </Button>
        </div>
      )}
    </Modal>
  );
}

export function CourseManagePage() {
  const { t, i18n } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();
  const id = Number(courseId);
  const navigate = useNavigate();

  const [tab, setTab] = useState<Tab>("lessons");
  const [course, setCourse] = useState<CourseDetails | null>(null);
  const [assignments, setAssignments] = useState<CourseAssignment[]>([]);
  const [liveSessions, setLiveSessions] = useState<CourseLiveSession[]>([]);
  const [exams, setExams] = useState<CourseExam[]>([]);
  const [certificates, setCertificates] = useState<CourseCertificates>({ issued: [], eligibleStudents: [] });
  const [isLoading, setIsLoading] = useState(true);
  const [modal, setModal] = useState<Tab | null>(null);
  const [attendanceSession, setAttendanceSession] = useState<CourseLiveSession | null>(null);
  const [lessonModal, setLessonModal] = useState<"none" | "new" | LessonSummary>("none");
  const [showEditCourse, setShowEditCourse] = useState(false);
  const [deleteError, setDeleteError] = useState<string | null>(null);
  const [issueStudentId, setIssueStudentId] = useState("");
  const [issueCertUrl, setIssueCertUrl] = useState("");
  const [issueError, setIssueError] = useState<string | null>(null);
  const [isIssuing, setIsIssuing] = useState(false);

  const loadCourse = () => fetchCourseById(id).then(setCourse);
  const loadAssignments = () => fetchCourseAssignments(id).then(setAssignments);
  const loadLiveSessions = () => fetchCourseLiveSessions(id).then(setLiveSessions);
  const loadExams = () => fetchCourseExams(id).then(setExams);
  const loadCertificates = () => fetchCourseCertificates(id).then(setCertificates);

  useEffect(() => {
    setIsLoading(true);
    Promise.all([loadCourse(), loadAssignments(), loadLiveSessions(), loadExams(), loadCertificates()]).finally(() =>
      setIsLoading(false)
    );
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id]);

  const handleIssueCertificate = async (e: FormEvent) => {
    e.preventDefault();
    if (!issueStudentId) return;
    setIssueError(null);
    setIsIssuing(true);
    try {
      await issueCertificate({ courseId: id, studentId: Number(issueStudentId), certificateUrl: issueCertUrl || undefined });
      setIssueStudentId("");
      setIssueCertUrl("");
      await loadCertificates();
    } catch (err) {
      setIssueError(getApiErrorMessage(err));
    } finally {
      setIsIssuing(false);
    }
  };

  const handleRevokeCertificate = async (certificateId: number) => {
    if (!window.confirm(t("courseManage.confirmRevokeCertificate"))) return;
    await revokeCertificate(certificateId);
    loadCertificates();
  };

  const handleDeleteLesson = async (lessonId: number) => {
    if (!window.confirm(t("courseManage.confirmDeleteLesson"))) return;
    await deleteLesson(lessonId);
    loadCourse();
  };

  const handleDeleteCourse = async () => {
    if (!window.confirm(t("courseManage.confirmDeleteCourse"))) return;
    setDeleteError(null);
    try {
      await deleteCourse(id);
      navigate("/dashboard/courses");
    } catch (err) {
      setDeleteError(getApiErrorMessage(err));
    }
  };

  if (isLoading || !course) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-4xl">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0">
          <p className="text-xs font-bold text-marker-dark">{course.subjectName}</p>
          <h1 className="mt-1 break-words font-display text-2xl font-extrabold text-ink">{course.title}</h1>
          <div className="mt-2">
            <Badge tone={course.isPublished ? "success" : "warning"}>
              {course.isPublished ? t("teacherCourses.published") : t("teacherCourses.underReview")}
            </Badge>
          </div>
        </div>
        <div className="flex flex-wrap items-center gap-2 sm:shrink-0">
          <Link to={`/dashboard/courses/${id}/analytics`}>
            <Button size="sm" variant="ghost">
              <BarChart3 className="h-4 w-4" />
              {t("courseManage.analytics")}
            </Button>
          </Link>
          <Button size="sm" variant="ghost" onClick={() => setShowEditCourse(true)}>
            <Pencil className="h-4 w-4" />
            {t("courseManage.editCourse")}
          </Button>
          <Button size="sm" variant="danger" onClick={handleDeleteCourse}>
            <Trash2 className="h-4 w-4" />
            {t("courseManage.delete")}
          </Button>
        </div>
      </div>
      {deleteError && <p className="mt-2 text-sm text-clay">{deleteError}</p>}

      <div className="mt-6 mb-6 flex gap-2 overflow-x-auto scrollbar-hide fade-edges-x border-b border-ink/10">
        {tabs.map((tabItem) => (
          <button
            key={tabItem.key}
            onClick={() => setTab(tabItem.key)}
            className={clsx(
              "shrink-0 whitespace-nowrap px-4 py-2.5 text-sm font-bold border-b-2 -mb-px transition-colors",
              tab === tabItem.key ? "border-marker text-ink" : "border-transparent text-slate hover:text-ink"
            )}
          >
            {t(tabItem.labelKey)}
          </button>
        ))}
      </div>

      {tab === "lessons" && (
        <div>
          <div className="mb-4 flex justify-end">
            <Button size="sm" onClick={() => setLessonModal("new")}>
              <Plus className="h-4 w-4" />
              {t("courseManage.addLesson")}
            </Button>
          </div>
          <div className="space-y-2">
            {course.lessons.map((lesson) => (
              <Card key={lesson.id} className="flex items-center gap-3 p-4">
                {lesson.isFreePreview ? <PlayCircle className="h-5 w-5 shrink-0 text-pine" /> : <Lock className="h-5 w-5 shrink-0 text-slate" />}
                <span className="min-w-0 flex-1 truncate font-bold text-ink">{lesson.title}</span>
                <button
                  onClick={() => setLessonModal(lesson)}
                  className="shrink-0 rounded p-1.5 text-slate hover:bg-ink/10 hover:text-ink"
                >
                  <Pencil className="h-4 w-4" />
                </button>
                <button
                  onClick={() => handleDeleteLesson(lesson.id)}
                  className="shrink-0 rounded p-1.5 text-slate hover:bg-clay/10 hover:text-clay"
                >
                  <Trash2 className="h-4 w-4" />
                </button>
              </Card>
            ))}
            {course.lessons.length === 0 && <p className="py-10 text-center text-slate">{t("courseManage.noLessonsYet")}</p>}
          </div>
        </div>
      )}

      {tab === "assignments" && (
        <div>
          <div className="mb-4 flex justify-end">
            <Button size="sm" onClick={() => setModal("assignments")}>
              <Plus className="h-4 w-4" />
              {t("courseManage.addAssignment")}
            </Button>
          </div>
          <div className="space-y-2">
            {assignments.map((a) => (
              <Card key={a.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
                <div>
                  <span className="font-bold text-ink">{a.title}</span>
                  <p className="text-sm text-slate">
                    {t("assignments.dueDate", { date: new Date(a.dueDate).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US") })}
                  </p>
                </div>
                <Link to={`/dashboard/assignments/${a.id}/submissions`}>
                  <Badge tone="neutral">{t("courseManage.submissionsCount", { count: a.submissionsCount })}</Badge>
                </Link>
              </Card>
            ))}
            {assignments.length === 0 && <p className="py-10 text-center text-slate">{t("courseManage.noAssignmentsYet")}</p>}
          </div>
        </div>
      )}

      {tab === "live" && (
        <div>
          <div className="mb-4 flex justify-end">
            <Button size="sm" onClick={() => setModal("live")}>
              <Plus className="h-4 w-4" />
              {t("courseManage.scheduleLive")}
            </Button>
          </div>
          <div className="space-y-2">
            {liveSessions.map((s) => (
              <Card key={s.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
                <div>
                  <span className="flex items-center gap-2 font-bold text-ink">
                    <Radio className="h-4 w-4 text-clay" />
                    {s.title}
                  </span>
                  <p className="text-sm text-slate">
                    {new Date(s.scheduledAt).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US")} · {s.provider}
                  </p>
                </div>
                <div className="flex items-center gap-2">
                  <Badge tone={s.status === "Live" ? "success" : s.status === "Ended" ? "neutral" : "warning"}>
                    {t(`liveSessionStatuses.${s.status}`)}
                  </Badge>
                  {s.status !== "Cancelled" && (
                    <Button size="sm" variant="ghost" onClick={() => setAttendanceSession(s)}>
                      <UserCheck className="h-4 w-4" />
                      {t("myStudents.attendance")}
                    </Button>
                  )}
                  {s.status === "Scheduled" && (
                    <Button size="sm" variant="ghost" onClick={() => startLiveSession(s.id).then(loadLiveSessions)}>
                      {t("courseManage.start")}
                    </Button>
                  )}
                  {s.status === "Live" && (
                    <Button size="sm" variant="danger" onClick={() => endLiveSession(s.id).then(loadLiveSessions)}>
                      {t("courseManage.end")}
                    </Button>
                  )}
                </div>
              </Card>
            ))}
            {liveSessions.length === 0 && <p className="py-10 text-center text-slate">{t("courseManage.noLiveScheduled")}</p>}
          </div>
        </div>
      )}

      {tab === "exams" && (
        <div>
          <div className="mb-4 flex justify-end">
            <Link to={`/dashboard/courses/${id}/exams/new`}>
              <Button size="sm">
                <Plus className="h-4 w-4" />
                {t("createExam.title")}
              </Button>
            </Link>
          </div>
          <div className="space-y-2">
            {exams.map((exam) => (
              <Card key={exam.examId} className="flex flex-wrap items-center justify-between gap-3 p-4">
                <div>
                  <span className="flex items-center gap-2 font-bold text-ink">
                    <FileText className="h-4 w-4 text-marker-dark" />
                    {exam.title}
                  </span>
                  <p className="mt-1 flex items-center gap-1.5 text-sm text-slate">
                    <Clock className="h-4 w-4" />
                    {t("courseExams.minutes", { count: exam.durationMinutes })}
                    {exam.totalMarks && ` · ${t("courseExams.marks", { count: exam.totalMarks })}`}
                  </p>
                </div>
                <Link to={`/dashboard/exams/${exam.examId}/grading`}>
                  <Button size="sm" variant="ghost">
                    {t("courseManage.grading")}
                  </Button>
                </Link>
              </Card>
            ))}
            {exams.length === 0 && <p className="py-10 text-center text-slate">{t("courseManage.noExamsYet")}</p>}
          </div>
        </div>
      )}

      {tab === "certificates" && (
        <div>
          <Card className="mb-6 p-5">
            <p className="mb-3 flex items-center gap-1.5 font-bold text-ink">
              <Award className="h-4 w-4 text-marker-dark" />
              {t("courseManage.issueCertificate")}
            </p>
            {certificates.eligibleStudents.length === 0 ? (
              <p className="text-sm text-slate">{t("courseManage.noEligibleStudents")}</p>
            ) : (
              <form onSubmit={handleIssueCertificate} className="flex flex-col gap-3 sm:flex-row sm:items-end">
                <Select
                  label={t("courseManage.student")} name="student"
                  value={issueStudentId}
                  onChange={(e) => setIssueStudentId(e.target.value)}
                  className="flex-1"
                  required
                >
                  <option value="">{t("courseManage.chooseStudent")}</option>
                  {certificates.eligibleStudents.map((s) => (
                    <option key={s.studentId} value={s.studentId}>
                      {s.studentName}
                    </option>
                  ))}
                </Select>
                <Input
                  label={t("courseManage.certificateDesignUrl")} name="certificateDesignUrl"
                  placeholder="https://..."
                  value={issueCertUrl}
                  onChange={(e) => setIssueCertUrl(e.target.value)}
                  className="flex-1"
                />
                <Button type="submit" size="sm" isLoading={isIssuing}>
                  {t("courseManage.issueCertificateButton")}
                </Button>
              </form>
            )}
            {issueError && <p className="mt-2 text-sm text-clay">{issueError}</p>}
          </Card>

          <div className="space-y-2">
            {certificates.issued.map((cert) => (
              <Card key={cert.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
                <div>
                  <span className="flex items-center gap-2 font-bold text-ink">
                    <Award className="h-4 w-4 text-pine" />
                    {cert.studentName}
                  </span>
                  <p className="mt-1 text-sm text-slate">
                    {t("courseManage.issuedAt", { date: new Date(cert.issuedAt).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US") })}
                  </p>
                </div>
                <div className="flex items-center gap-3">
                  <Link to={`/certificates/${cert.id}`} target="_blank" className="text-sm font-bold text-pine hover:underline">
                    {t("courseManage.view")}
                  </Link>
                  <button
                    onClick={() => handleRevokeCertificate(cert.id)}
                    className="rounded p-1.5 text-slate hover:bg-clay/10 hover:text-clay"
                    title={t("courseManage.revokeCertificate")}
                  >
                    <X className="h-4 w-4" />
                  </button>
                </div>
              </Card>
            ))}
            {certificates.issued.length === 0 && <p className="py-10 text-center text-slate">{t("courseManage.noCertificatesYet")}</p>}
          </div>
        </div>
      )}

      {lessonModal !== "none" && (
        <LessonFormModal
          courseId={id}
          subjectId={course.subjectId}
          nextOrder={course.lessons.length}
          lesson={lessonModal === "new" ? null : lessonModal}
          onClose={() => setLessonModal("none")}
          onSaved={loadCourse}
        />
      )}
      {modal === "assignments" && <AddAssignmentModal courseId={id} onClose={() => setModal(null)} onCreated={loadAssignments} />}
      {modal === "live" && <AddLiveSessionModal courseId={id} onClose={() => setModal(null)} onCreated={loadLiveSessions} />}
      {attendanceSession && (
        <AttendanceModal
          liveSessionId={attendanceSession.id}
          sessionTitle={attendanceSession.title}
          onClose={() => setAttendanceSession(null)}
        />
      )}
      {showEditCourse && (
        <EditCourseModal course={course} onClose={() => setShowEditCourse(false)} onSaved={loadCourse} />
      )}
    </div>
  );
}
