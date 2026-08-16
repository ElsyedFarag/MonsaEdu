import { type FormEvent, useEffect, useMemo, useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ArrowDown, ArrowUp, Plus, X } from "lucide-react";
import { createExam, createQuestion, fetchQuestionBank } from "../../lib/api/exams";
import { fetchCourseById } from "../../lib/api/courses";
import { getApiErrorMessage } from "../../lib/api/client";
import type { CourseDetails } from "../../types/course";
import type { QuestionBankItem, QuestionType } from "../../types/exam";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Modal } from "../../components/ui/Modal";
import { Spinner } from "../../components/ui/Spinner";

const questionTypes: QuestionType[] = ["MCQ", "TrueFalse", "Fill", "Order", "Essay", "ImageUpload"];

function CreateQuestionModal({
  subjectId,
  onClose,
  onCreated,
}: {
  subjectId: number;
  onClose: () => void;
  onCreated: () => void;
}) {
  const { t } = useTranslation();
  const [questionType, setQuestionType] = useState<QuestionType>("MCQ");
  const [questionText, setQuestionText] = useState("");
  const [marks, setMarks] = useState("1");
  const [choices, setChoices] = useState<{ text: string; isCorrect: boolean }[]>([
    { text: "", isCorrect: true },
    { text: "", isCorrect: false },
  ]);
  const [fillAnswer, setFillAnswer] = useState("");
  const [orderItems, setOrderItems] = useState<string[]>(["", ""]);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const needsChoices = questionType === "MCQ" || questionType === "TrueFalse";
  const isOrder = questionType === "Order";

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await createQuestion({
        subjectId,
        questionText,
        questionType,
        marks: Number(marks),
        difficulty: "Medium",
        choices: needsChoices
          ? choices.filter((c) => c.text.trim()).map((c) => ({ choiceText: c.text, isCorrect: c.isCorrect }))
          : questionType === "Fill"
            ? [{ choiceText: fillAnswer, isCorrect: true }]
            : isOrder
              ? orderItems.filter((t) => t.trim()).map((t) => ({ choiceText: t, isCorrect: false }))
              : undefined,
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
    <Modal title={t("createExam.newQuestion")} onClose={onClose}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <Select
          label={t("createExam.questionType")} name="questionType"
          value={questionType}
          onChange={(e) => {
            const type = e.target.value as QuestionType;
            setQuestionType(type);
            if (type === "TrueFalse")
              setChoices([
                { text: t("createExam.true"), isCorrect: true },
                { text: t("createExam.false"), isCorrect: false },
              ]);
          }}
        >
          {questionTypes.map((type) => (
            <option key={type} value={type}>
              {t(`questionTypes.${type}`)}
            </option>
          ))}
        </Select>

        <Input label={t("createExam.questionText")} name="questionText" value={questionText} onChange={(e) => setQuestionText(e.target.value)} required />
        <Input
          label={t("createExam.defaultMarks")} name="defaultMarks"
          type="number"
          min={0.5}
          step={0.5}
          value={marks}
          onChange={(e) => setMarks(e.target.value)}
          required
        />

        {needsChoices && (
          <div className="flex flex-col gap-2">
            <span className="text-sm font-bold text-ink">{t("createExam.choicesLabel")}</span>
            {choices.map((choice, index) => (
              <div key={index} className="flex items-center gap-2">
                <input
                  type="radio"
                  name="correct-choice"
                  checked={choice.isCorrect}
                  onChange={() =>
                    setChoices((prev) => prev.map((c, i) => ({ ...c, isCorrect: i === index })))
                  }
                  className="h-4 w-4 accent-ink"
                />
                <Input
                  value={choice.text}
                  onChange={(e) =>
                    setChoices((prev) => prev.map((c, i) => (i === index ? { ...c, text: e.target.value } : c)))
                  }
                  placeholder={t("createExam.choicePlaceholder", { number: index + 1 })}
                  className="flex-1"
                  disabled={questionType === "TrueFalse"}
                />
                {questionType === "MCQ" && choices.length > 2 && (
                  <button
                    type="button"
                    onClick={() => setChoices((prev) => prev.filter((_, i) => i !== index))}
                    className="rounded-lg p-2 text-slate hover:bg-clay-light hover:text-clay"
                  >
                    <X className="h-4 w-4" />
                  </button>
                )}
              </div>
            ))}
            {questionType === "MCQ" && (
              <button
                type="button"
                onClick={() => setChoices((prev) => [...prev, { text: "", isCorrect: false }])}
                className="mt-1 flex items-center gap-1.5 text-sm font-bold text-ink hover:text-marker-dark"
              >
                <Plus className="h-4 w-4" />
                {t("createExam.addChoice")}
              </button>
            )}
          </div>
        )}

        {questionType === "Fill" && (
          <Input label={t("createExam.modelAnswer")} name="modelAnswer" value={fillAnswer} onChange={(e) => setFillAnswer(e.target.value)} required />
        )}

        {isOrder && (
          <div className="flex flex-col gap-2">
            <span className="text-sm font-bold text-ink">{t("createExam.orderItemsLabel")}</span>
            <p className="text-sm text-slate">{t("createExam.orderItemsHint")}</p>
            {orderItems.map((item, index) => (
              <div key={index} className="flex items-center gap-2">
                <span className="w-5 shrink-0 text-center text-sm font-bold text-slate">{index + 1}</span>
                <Input
                  value={item}
                  onChange={(e) => setOrderItems((prev) => prev.map((v, i) => (i === index ? e.target.value : v)))}
                  placeholder={t("createExam.choicePlaceholder", { number: index + 1 })}
                  className="flex-1"
                />
                <button
                  type="button"
                  disabled={index === 0}
                  onClick={() =>
                    setOrderItems((prev) => {
                      const next = [...prev];
                      [next[index - 1], next[index]] = [next[index], next[index - 1]];
                      return next;
                    })
                  }
                  className="rounded-lg p-2 text-slate hover:bg-ink/10 hover:text-ink disabled:opacity-30"
                  title={t("createExam.moveUp")}
                >
                  <ArrowUp className="h-4 w-4" />
                </button>
                <button
                  type="button"
                  disabled={index === orderItems.length - 1}
                  onClick={() =>
                    setOrderItems((prev) => {
                      const next = [...prev];
                      [next[index], next[index + 1]] = [next[index + 1], next[index]];
                      return next;
                    })
                  }
                  className="rounded-lg p-2 text-slate hover:bg-ink/10 hover:text-ink disabled:opacity-30"
                  title={t("createExam.moveDown")}
                >
                  <ArrowDown className="h-4 w-4" />
                </button>
                {orderItems.length > 2 && (
                  <button
                    type="button"
                    onClick={() => setOrderItems((prev) => prev.filter((_, i) => i !== index))}
                    className="rounded-lg p-2 text-slate hover:bg-clay-light hover:text-clay"
                  >
                    <X className="h-4 w-4" />
                  </button>
                )}
              </div>
            ))}
            <button
              type="button"
              onClick={() => setOrderItems((prev) => [...prev, ""])}
              className="mt-1 flex items-center gap-1.5 text-sm font-bold text-ink hover:text-marker-dark"
            >
              <Plus className="h-4 w-4" />
              {t("createExam.addChoice")}
            </button>
          </div>
        )}

        {(questionType === "Essay" || questionType === "ImageUpload") && (
          <p className="rounded-lg bg-marker/10 p-3 text-sm text-ink/80">{t("createExam.manualGradingNote")}</p>
        )}

        {error && <p className="text-sm text-clay">{error}</p>}

        <Button type="submit" isLoading={isSubmitting}>
          {t("createExam.addToBank")}
        </Button>
      </form>
    </Modal>
  );
}

export function CreateExamPage() {
  const { t } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();
  const id = Number(courseId);
  const navigate = useNavigate();

  const [course, setCourse] = useState<CourseDetails | null>(null);
  const [questionBank, setQuestionBank] = useState<QuestionBankItem[]>([]);
  const [selected, setSelected] = useState<Record<number, number>>({}); // questionId -> marks
  const [showQuestionModal, setShowQuestionModal] = useState(false);
  const [isLoading, setIsLoading] = useState(true);

  const [title, setTitle] = useState("");
  const [durationMinutes, setDurationMinutes] = useState("30");
  const [shuffleQuestions, setShuffleQuestions] = useState(true);
  const [showResultImmediately, setShowResultImmediately] = useState(true);
  const [passingPercentage, setPassingPercentage] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadQuestionBank = (subjectId: number) => fetchQuestionBank(subjectId).then(setQuestionBank);

  useEffect(() => {
    setIsLoading(true);
    fetchCourseById(id)
      .then(async (c) => {
        setCourse(c);
        await loadQuestionBank(c.subjectId);
      })
      .finally(() => setIsLoading(false));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id]);

  const toggleQuestion = (question: QuestionBankItem) => {
    setSelected((prev) => {
      const next = { ...prev };
      if (question.id in next) delete next[question.id];
      else next[question.id] = question.marks;
      return next;
    });
  };

  const totalMarks = useMemo(() => Object.values(selected).reduce((sum, m) => sum + m, 0), [selected]);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);

    const questions = Object.entries(selected).map(([questionId, marks]) => ({ questionId: Number(questionId), marks }));
    if (questions.length === 0) {
      setError(t("createExam.chooseAtLeastOne"));
      return;
    }

    setIsSubmitting(true);
    try {
      await createExam({
        courseId: id,
        title,
        durationMinutes: Number(durationMinutes),
        shuffleQuestions,
        showResultImmediately,
        questions,
        passingPercentage: passingPercentage ? Number(passingPercentage) : undefined,
      });
      navigate(`/dashboard/courses/${id}/manage`);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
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
    <div className="mx-auto max-w-3xl pb-24">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("createExam.title")}</h1>
      <p className="mt-1 text-slate">{course.title}</p>

      <form onSubmit={handleSubmit}>
        <Card className="mt-6 p-6">
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Input label={t("createExam.examTitle")} name="examTitle" value={title} onChange={(e) => setTitle(e.target.value)} required />
            <Input
              label={t("createExam.durationMinutes")} name="durationMinutes"
              type="number"
              min={1}
              value={durationMinutes}
              onChange={(e) => setDurationMinutes(e.target.value)}
              required
            />
          </div>
          <div className="mt-4">
            <Input
              label={t("createExam.passingPercentage")} name="passingPercentage"
              type="number"
              min={1}
              max={100}
              value={passingPercentage}
              onChange={(e) => setPassingPercentage(e.target.value)}
              placeholder="50"
            />
            <p className="mt-1 text-xs text-slate">{t("createExam.passingPercentageHint")}</p>
          </div>
          <div className="mt-4 flex gap-6">
            <label className="flex items-center gap-2 text-sm font-bold text-ink">
              <input type="checkbox" checked={shuffleQuestions} onChange={(e) => setShuffleQuestions(e.target.checked)} className="h-4 w-4 accent-ink" />
              {t("createExam.shuffleQuestions")}
            </label>
            <label className="flex items-center gap-2 text-sm font-bold text-ink">
              <input
                type="checkbox"
                checked={showResultImmediately}
                onChange={(e) => setShowResultImmediately(e.target.checked)}
                className="h-4 w-4 accent-ink"
              />
              {t("createExam.showResultImmediately")}
            </label>
          </div>
        </Card>

        <div className="mt-6 flex items-center justify-between">
          <h2 className="font-display text-lg font-bold text-ink">
            {t("createExam.chooseFromBank")}{" "}
            <span className="font-normal text-slate">
              ({t("createExam.selectedCount", { count: Object.keys(selected).length, marks: totalMarks })})
            </span>
          </h2>
          <Button type="button" size="sm" variant="ghost" onClick={() => setShowQuestionModal(true)}>
            <Plus className="h-4 w-4" />
            {t("createExam.newQuestion")}
          </Button>
        </div>

        <div className="mt-4 space-y-2">
          {questionBank.map((q) => (
            <Card
              key={q.id}
              className={`flex cursor-pointer items-center justify-between p-4 ${q.id in selected ? "border-marker bg-marker/5" : ""}`}
              onClick={() => toggleQuestion(q)}
            >
              <div className="flex items-center gap-3">
                <input type="checkbox" checked={q.id in selected} onChange={() => toggleQuestion(q)} onClick={(e) => e.stopPropagation()} className="h-4 w-4 accent-ink" />
                <div>
                  <p className="font-bold text-ink">{q.questionText}</p>
                  <p className="text-sm text-slate">
                    {t(`questionTypes.${q.questionType}`)} · {t("createExam.defaultMarksValue", { count: q.marks })}
                  </p>
                </div>
              </div>
            </Card>
          ))}
          {questionBank.length === 0 && (
            <p className="py-10 text-center text-slate">{t("createExam.bankEmpty")}</p>
          )}
        </div>

        {error && <p className="mt-4 text-center text-sm text-clay">{error}</p>}

        <div className="fixed inset-x-0 bottom-0 border-t border-ink/10 bg-paper/95 p-4 backdrop-blur [will-change:backdrop-filter] [transform:translateZ(0)]">
          <div className="mx-auto flex max-w-3xl justify-end">
            <Button type="submit" size="lg" isLoading={isSubmitting}>
              {t("createExam.createExam")}
            </Button>
          </div>
        </div>
      </form>

      {showQuestionModal && (
        <CreateQuestionModal
          subjectId={course.subjectId}
          onClose={() => setShowQuestionModal(false)}
          onCreated={() => loadQuestionBank(course.subjectId)}
        />
      )}
    </div>
  );
}
