import { memo, useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { AlertTriangle, ArrowDown, ArrowUp, Clock, GripVertical } from "lucide-react";
import { startExamAttempt, submitExamAttempt, recordExamViolation } from "../../lib/api/exams";
import type { AnswerInput, ExamQuestionForStudent, StartExamAttemptResult } from "../../types/exam";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Spinner } from "../../components/ui/Spinner";
import { FileUploadField } from "../../components/FileUploadField";
import { getApiErrorMessage } from "../../lib/api/client";

function formatTime(totalSeconds: number) {
  const m = Math.floor(totalSeconds / 60)
    .toString()
    .padStart(2, "0");
  const s = Math.floor(totalSeconds % 60)
    .toString()
    .padStart(2, "0");
  return `${m}:${s}`;
}

// عدّاد الوقت المتبقي - اتفصل لمكوّن مستقل عمدًا (بدل ما secondsLeft يعيش كـ state في
// ExamTakingPage نفسها) لأن التصميم القديم كان بيعمل setState كل ثانية بالظبط في الصفحة الرئيسية،
// وده كان بيسبب إعادة رندر لكل شبكة الأسئلة (ممكن تبقى 30-50 سؤال، كل واحد فيه Card + خيارات)
// كل ثانية - ده اللي كان بيحس الطالب إنه "تقطع" وهو بيحاول يدوس على إجابة وسط الامتحان، بالظبط
// في أسوأ وقت ممكن (تحت ضغط الوقت). دلوقتي العدّاد بيعيد رندر نفسه بس، مش باقي الصفحة.
function ExamTimer({ initialSeconds, onExpire }: { initialSeconds: number; onExpire: () => void }) {
  const [secondsLeft, setSecondsLeft] = useState(initialSeconds);
  // بنمسك آخر نسخة من onExpire (اللي هي handleSubmit، وبتتغيّر مرجعيتها كل ما answers تتغيّر)
  // في ref بدل ما تبقى Dependency للـ effect - عشان الـ interval يتعمله مرة واحدة بس عند التحميل
  // ويفضل شغال من غير انقطاع أو Reset لحد ما الوقت يخلص، حتى لو الطالب بيجاوب على أسئلة باستمرار
  const onExpireRef = useRef(onExpire);
  useEffect(() => {
    onExpireRef.current = onExpire;
  }, [onExpire]);

  useEffect(() => {
    const interval = setInterval(() => {
      setSecondsLeft((prev) => {
        if (prev <= 1) {
          clearInterval(interval);
          onExpireRef.current();
          return 0;
        }
        return prev - 1;
      });
    }, 1000);
    return () => clearInterval(interval);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const isUrgent = secondsLeft <= 60;
  return (
    <span className={`flex items-center gap-2 font-display text-lg font-extrabold ${isUrgent ? "text-clay" : "text-ink"}`}>
      <Clock className="h-5 w-5" />
      {formatTime(secondsLeft)}
    </span>
  );
}

const QuestionField = memo(function QuestionField({
  question,
  value,
  onChange,
  answerPlaceholder,
}: {
  question: ExamQuestionForStudent;
  // بقت ممكن تكون undefined (بدل ما الأب يعمل object جديد كل مرة كـ fallback للسؤال الغير
  // مُجاب - ده كان بيمنع React.memo يشتغل صح، لأن أي object جديد يعتبر "props اتغيّرت" حتى لو
  // القيمة الفعلية واحدة) - القيمة الافتراضية بتتحسب جوه المكوّن نفسه دلوقتي (راجع `current` تحت)
  value: AnswerInput | undefined;
  onChange: (answer: AnswerInput) => void;
  answerPlaceholder: string;
}) {
  const { t } = useTranslation();
  const current = value ?? { questionId: question.questionId };

  if (question.questionType === "MCQ" || question.questionType === "TrueFalse") {
    return (
      <div className="flex flex-col gap-2">
        {question.choices?.map((choice) => (
          <label
            key={choice.id}
            className="flex cursor-pointer items-center gap-3 rounded-lg border border-ink/10 px-4 py-3 has-[:checked]:border-marker has-[:checked]:bg-marker/10"
          >
            <input
              type="radio"
              name={`q-${question.questionId}`}
              checked={current.selectedChoiceId === choice.id}
              onChange={() => onChange({ questionId: question.questionId, selectedChoiceId: choice.id })}
              className="h-4 w-4 accent-ink"
            />
            <span className="text-ink">{choice.choiceText}</span>
          </label>
        ))}
      </div>
    );
  }

  if (question.questionType === "Fill") {
    return (
      <Input
        placeholder={answerPlaceholder}
        value={current.answerText ?? ""}
        onChange={(e) => onChange({ questionId: question.questionId, answerText: e.target.value })}
      />
    );
  }

  if (question.questionType === "Essay") {
    return (
      <textarea
        className="min-h-28 w-full rounded-lg border border-ink/15 bg-surface p-4 text-ink focus:outline-none focus:ring-2 focus:ring-marker/60"
        placeholder={answerPlaceholder}
        value={current.answerText ?? ""}
        onChange={(e) => onChange({ questionId: question.questionId, answerText: e.target.value })}
      />
    );
  }

  // سؤال رفع صورة: رفع فعلي للملف على السيرفر (purpose: exam-answer)، والرابط الراجع بيتخزن
  // في uploadedFileUrl بتاع الإجابة - راجع GradeAttemptPage اللي بيعرضه للمدرس وقت التصحيح.
  // بنسيب خانة نص اختيارية جنبها كمان (answerText) لأي ملاحظة إضافية من الطالب على الصورة.
  if (question.questionType === "ImageUpload") {
    return (
      <div className="flex flex-col gap-3">
        <FileUploadField
          label={t("examTaking.uploadAnswerImage")}
          purpose="exam-answer"
          accept="image/*"
          value={current.uploadedFileUrl ?? ""}
          onChange={(url) => onChange({ ...current, questionId: question.questionId, uploadedFileUrl: url })}
        />
        <textarea
          className="min-h-20 w-full rounded-lg border border-ink/15 bg-surface p-4 text-ink focus:outline-none focus:ring-2 focus:ring-marker/60"
          placeholder={answerPlaceholder}
          value={current.answerText ?? ""}
          onChange={(e) => onChange({ ...current, questionId: question.questionId, answerText: e.target.value })}
        />
      </div>
    );
  }

  // سؤال الترتيب: العناصر بتوصل من السيرفر مخلوطة عشوائيًا (راجع StartExamAttemptCommand)،
  // والطالب بيرتّبها بأزرار تحريك لأعلى/لأسفل. الترتيب الحالي بييجي من current.orderedChoiceIds
  // (بيتهيّأ بالترتيب المخلوط الأصلي أول ما الامتحان يبدأ - راجع useEffect تحت)
  const orderedIds = current.orderedChoiceIds ?? question.choices?.map((c) => c.id) ?? [];
  const choiceById = new Map((question.choices ?? []).map((c) => [c.id, c.choiceText]));

  const moveItem = (index: number, direction: -1 | 1) => {
    const target = index + direction;
    if (target < 0 || target >= orderedIds.length) return;
    const next = [...orderedIds];
    [next[index], next[target]] = [next[target], next[index]];
    onChange({ questionId: question.questionId, orderedChoiceIds: next });
  };

  return (
    <div className="flex flex-col gap-2">
      {orderedIds.map((choiceId, index) => (
        <div key={choiceId} className="flex items-center gap-2 rounded-lg border border-ink/10 px-4 py-3">
          <GripVertical className="h-4 w-4 shrink-0 text-slate/50" />
          <span className="w-5 shrink-0 text-center text-sm font-bold text-slate">{index + 1}</span>
          <span className="flex-1 text-ink">{choiceById.get(choiceId)}</span>
          <button
            type="button"
            disabled={index === 0}
            onClick={() => moveItem(index, -1)}
            className="rounded-lg p-1.5 text-slate hover:bg-ink/10 hover:text-ink disabled:opacity-30"
          >
            <ArrowUp className="h-4 w-4" />
          </button>
          <button
            type="button"
            disabled={index === orderedIds.length - 1}
            onClick={() => moveItem(index, 1)}
            className="rounded-lg p-1.5 text-slate hover:bg-ink/10 hover:text-ink disabled:opacity-30"
          >
            <ArrowDown className="h-4 w-4" />
          </button>
        </div>
      ))}
    </div>
  );
});

export function ExamTakingPage() {
  const { t } = useTranslation();
  const { examId } = useParams<{ examId: string }>();
  const navigate = useNavigate();

  const [attempt, setAttempt] = useState<StartExamAttemptResult | null>(null);
  const [answers, setAnswers] = useState<Record<number, AnswerInput>>({});
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [tabSwitchCount, setTabSwitchCount] = useState(0);
  const hasSubmitted = useRef(false);

  useEffect(() => {
    if (!examId) return;
    startExamAttempt(Number(examId))
      .then((data) => {
        setAttempt(data);
        // بنهيّئ إجابة افتراضية لأسئلة الترتيب بالترتيب المخلوط الجاي من السيرفر (أول عرض للسؤال)،
        // عشان واجهة الترتيب تبدأ بحالة صالحة من غير ما الطالب يلمسها، وعشان لو سلّم من غير ما
        // يعدّل ترتيب أي سؤال ترتيب، يترسل نفس الترتيب اللي شافه (مش إجابة فاضية)
        const orderDefaults: Record<number, AnswerInput> = {};
        for (const q of data.questions) {
          if (q.questionType === "Order" && q.choices) {
            orderDefaults[q.questionId] = { questionId: q.questionId, orderedChoiceIds: q.choices.map((c) => c.id) };
          }
        }
        if (Object.keys(orderDefaults).length > 0) {
          setAnswers((prev) => ({ ...orderDefaults, ...prev }));
        }
      })
      .catch((err) => setError(getApiErrorMessage(err)));
  }, [examId]);

  const handleSubmit = useCallback(async () => {
    if (!attempt || hasSubmitted.current) return;
    hasSubmitted.current = true;
    setIsSubmitting(true);
    try {
      await submitExamAttempt(attempt.attemptId, Object.values(answers));
      navigate(`/dashboard/attempts/${attempt.attemptId}/result`, { replace: true });
    } catch (err) {
      setError(getApiErrorMessage(err));
      hasSubmitted.current = false;
    } finally {
      setIsSubmitting(false);
    }
  }, [attempt, answers, navigate]);

  // مرجعية ثابتة (نفس الـ function على مدار عمر الصفحة) بتاخد الإجابة كاملة (فيها questionId
  // بالفعل) - بنمررها زي ما هي لكل سؤال بدل ما نلف onChange كل سؤال بـ arrow function جديدة
  // جوه .map()، عشان React.memo على QuestionField يشتغل فعليًا (راجع الكومنت فوق QuestionField)
  const handleAnswerChange = useCallback((answer: AnswerInput) => {
    setAnswers((prev) => ({ ...prev, [answer.questionId]: answer }));
  }, []);

  useEffect(() => {
    const warnBeforeLeave = (e: BeforeUnloadEvent) => {
      e.preventDefault();
    };
    window.addEventListener("beforeunload", warnBeforeLeave);
    return () => window.removeEventListener("beforeunload", warnBeforeLeave);
  }, []);

  // كشف غش (المستوى 1): كل مرة الطالب يبدّل تبويب أو يصغّر النافذة وقت ما الامتحان لسه شغال،
  // نبعت للباك اند يسجّل العدّاد (يظهر للمدرس وقت التصحيح) ونعرض تنبيه بسيط للطالب. مفيش أي
  // إجراء تلقائي زي تسليم الامتحان قسريًا - العدّاد ده مؤشر بس، والقرار النهائي للمدرس
  useEffect(() => {
    if (!attempt || hasSubmitted.current) return;

    const onVisibilityChange = () => {
      if (document.hidden && !hasSubmitted.current) {
        recordExamViolation(attempt.attemptId)
          .then(setTabSwitchCount)
          .catch(() => {
            // فشل نداء التسجيل (شبكة ضعيفة مثلًا) - مش هيوقف الطالب عن أداء الامتحان،
            // هيتسجل في المرة الجاية لو تكرر الأمر
          });
      }
    };

    document.addEventListener("visibilitychange", onVisibilityChange);
    return () => document.removeEventListener("visibilitychange", onVisibilityChange);
  }, [attempt]);

  const answeredCount = useMemo(() => Object.keys(answers).length, [answers]);

  if (error && !attempt) {
    return (
      <div className="mx-auto max-w-lg py-20 text-center">
        <AlertTriangle className="mx-auto h-10 w-10 text-clay" />
        <p className="mt-4 font-bold text-ink">{error}</p>
      </div>
    );
  }

  if (!attempt) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl pb-24">
      <div className="sticky top-16 z-10 mb-6 flex items-center justify-between rounded-xl bg-surface p-4 shadow-sm">
        <span className="text-sm font-bold text-slate">
          {t("examTaking.answeredOf", { answered: answeredCount, total: attempt.questions.length })}
        </span>
        {/* بنستخدم remainingSeconds الجاي من السيرفر (بيعكس الوقت الفعلي المتبقي) مش durationMinutes
            كاملة، عشان لو ده استئناف لمحاولة شغالة بالفعل (بعد Refresh) ميكسبش وقت إضافي مجانًا.
            العدّاد بقى مكوّن مستقل (راجع تعريفه فوق) - بيتحرك لوحده من غير ما يرندر باقي الصفحة */}
        <ExamTimer initialSeconds={attempt.remainingSeconds} onExpire={handleSubmit} />
      </div>

      {tabSwitchCount > 0 && (
        <div className="mb-6 flex items-center gap-2 rounded-xl border border-marker/30 bg-marker/10 px-4 py-3 text-sm font-bold text-marker-dark">
          <AlertTriangle className="h-4 w-4 shrink-0" />
          <span>
            {t("examTaking.tabSwitchWarning")} {t("examTaking.tabSwitchWarningCount", { count: tabSwitchCount })}
          </span>
        </div>
      )}

      <div className="space-y-5">
        {attempt.questions.map((question, index) => (
          <Card key={question.questionId} className="p-6">
            <p className="mb-4 font-bold text-ink">
              {index + 1}. {question.questionText}
              <span className="ms-2 text-sm font-normal text-slate">
                ({t("courseExams.marks", { count: question.marks })})
              </span>
            </p>
            <QuestionField
              question={question}
              value={answers[question.questionId]}
              onChange={handleAnswerChange}
              answerPlaceholder={t("examTaking.answerPlaceholder")}
            />
          </Card>
        ))}
      </div>

      {error && <p className="mt-4 text-center text-sm text-clay">{error}</p>}

      <div className="fixed inset-x-0 bottom-0 border-t border-ink/10 bg-paper/95 p-4 backdrop-blur [will-change:backdrop-filter] [transform:translateZ(0)]">
        <div className="mx-auto flex max-w-3xl justify-end">
          <Button size="lg" isLoading={isSubmitting} onClick={handleSubmit}>
            {t("examTaking.submitExam")}
          </Button>
        </div>
      </div>
    </div>
  );
}
