import { type FormEvent, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { ArrowDown, ArrowUp, Layers, Lock, Pencil, Plus, Trash2, X } from "lucide-react";
import { createQuestion, deleteQuestion, fetchQuestionBank, updateQuestion } from "../../lib/api/exams";
import { fetchGrades, fetchSubjects } from "../../lib/api/lookups";
import { getApiErrorMessage } from "../../lib/api/client";
import type { Grade, Subject } from "../../types/course";
import type { QuestionBankItem, QuestionType } from "../../types/exam";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Modal } from "../../components/ui/Modal";
import { Spinner } from "../../components/ui/Spinner";

const questionTypes: QuestionType[] = ["MCQ", "TrueFalse", "Fill", "Order", "Essay", "ImageUpload"];

function QuestionFormModal({
  subjectId,
  question,
  onClose,
  onSaved,
}: {
  subjectId: number;
  question: QuestionBankItem | null;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { t } = useTranslation();
  const isEdit = Boolean(question);
  const [questionType, setQuestionType] = useState<QuestionType>(question?.questionType ?? "MCQ");
  const [questionText, setQuestionText] = useState(question?.questionText ?? "");
  const [marks, setMarks] = useState(String(question?.marks ?? 1));
  const needsChoices = questionType === "MCQ" || questionType === "TrueFalse";
  const isOrder = questionType === "Order";
  const [choices, setChoices] = useState<{ text: string; isCorrect: boolean }[]>(
    question && needsChoices && question.choices.length > 0
      ? question.choices.map((c) => ({ text: c.choiceText, isCorrect: c.isCorrect }))
      : [
          { text: "", isCorrect: true },
          { text: "", isCorrect: false },
        ]
  );
  const [fillAnswer, setFillAnswer] = useState(question?.questionType === "Fill" ? (question.choices[0]?.choiceText ?? "") : "");
  // عناصر سؤال الترتيب - مخزّنة زي أي Choices عادية، بس الترتيب هنا (مش isCorrect) هو اللي بيحدد
  // الإجابة الصح، عشان كده فيه أزرار تحريك لأعلى/لأسفل بدل راديو "الإجابة الصحيحة"
  const [orderItems, setOrderItems] = useState<string[]>(
    question && question.questionType === "Order" && question.choices.length > 0
      ? question.choices.map((c) => c.choiceText)
      : ["", ""]
  );
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      const choicesPayload = needsChoices
        ? choices.filter((c) => c.text.trim()).map((c) => ({ choiceText: c.text, isCorrect: c.isCorrect }))
        : questionType === "Fill"
          ? [{ choiceText: fillAnswer, isCorrect: true }]
          : isOrder
            ? orderItems.filter((t) => t.trim()).map((t) => ({ choiceText: t, isCorrect: false }))
            : undefined;

      if (isEdit && question) {
        await updateQuestion(question.id, {
          questionText,
          marks: Number(marks),
          difficulty: "Medium",
          choices: choicesPayload,
        });
      } else {
        await createQuestion({
          subjectId,
          questionText,
          questionType,
          marks: Number(marks),
          difficulty: "Medium",
          choices: choicesPayload,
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
    <Modal title={isEdit ? t("questionBank.editQuestion") : t("createExam.newQuestion")} onClose={onClose}>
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
          disabled={isEdit}
        >
          {questionTypes.map((type) => (
            <option key={type} value={type}>
              {t(`questionTypes.${type}`)}
            </option>
          ))}
        </Select>

        <Input label={t("createExam.questionText")} name="questionText" value={questionText} onChange={(e) => setQuestionText(e.target.value)} required />
        <Input label={t("createExam.defaultMarks")} name="defaultMarks" type="number" min={0.5} step={0.5} value={marks} onChange={(e) => setMarks(e.target.value)} required />

        {needsChoices && (
          <div className="flex flex-col gap-2">
            <span className="text-sm font-bold text-ink">{t("createExam.choicesLabel")}</span>
            {choices.map((choice, index) => (
              <div key={index} className="flex items-center gap-2">
                <input
                  type="radio"
                  name="correct-choice"
                  checked={choice.isCorrect}
                  onChange={() => setChoices((prev) => prev.map((c, i) => ({ ...c, isCorrect: i === index })))}
                  className="h-4 w-4 accent-ink"
                />
                <Input
                  value={choice.text}
                  onChange={(e) => setChoices((prev) => prev.map((c, i) => (i === index ? { ...c, text: e.target.value } : c)))}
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
          {isEdit ? t("courseManage.saveChanges") : t("createExam.addToBank")}
        </Button>
      </form>
    </Modal>
  );
}

export function QuestionBankPage() {
  const { t } = useTranslation();
  const [grades, setGrades] = useState<Grade[]>([]);
  const [subjects, setSubjects] = useState<Subject[]>([]);
  const [gradeId, setGradeId] = useState("");
  const [subjectId, setSubjectId] = useState("");
  const [questions, setQuestions] = useState<QuestionBankItem[]>([]);
  const [isLoadingQuestions, setIsLoadingQuestions] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [modalState, setModalState] = useState<"none" | "new" | QuestionBankItem>("none");

  useEffect(() => {
    fetchGrades().then(setGrades);
  }, []);

  useEffect(() => {
    if (!gradeId) {
      setSubjects([]);
      setSubjectId("");
      return;
    }
    fetchSubjects(Number(gradeId)).then(setSubjects);
    setSubjectId("");
  }, [gradeId]);

  const loadQuestions = () => {
    if (!subjectId) return;
    setIsLoadingQuestions(true);
    setError(null);
    fetchQuestionBank(Number(subjectId))
      .then(setQuestions)
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoadingQuestions(false));
  };

  useEffect(loadQuestions, [subjectId]); // eslint-disable-line react-hooks/exhaustive-deps

  const handleDelete = async (question: QuestionBankItem) => {
    if (!window.confirm(t("questionBank.confirmDelete"))) return;
    setError(null);
    try {
      await deleteQuestion(question.id);
      loadQuestions();
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  return (
    <div className="mx-auto max-w-3xl">
      <div className="mb-6 flex items-center justify-between">
        <h1 className="font-display text-2xl font-extrabold text-ink">{t("questionBank.title")}</h1>
        {subjectId && (
          <Button size="sm" onClick={() => setModalState("new")}>
            <Plus className="h-4 w-4" />
            {t("createExam.newQuestion")}
          </Button>
        )}
      </div>

      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
        <Select label={t("teacherCourses.grade")} name="grade" value={gradeId} onChange={(e) => setGradeId(e.target.value)}>
          <option value="">{t("teacherCourses.chooseGrade")}</option>
          {grades.map((g) => (
            <option key={g.id} value={g.id}>
              {g.name}
            </option>
          ))}
        </Select>
        <Select label={t("teacherCourses.subject")} name="subject" value={subjectId} onChange={(e) => setSubjectId(e.target.value)} disabled={!gradeId}>
          <option value="">{t("teacherCourses.chooseSubject")}</option>
          {subjects.map((s) => (
            <option key={s.id} value={s.id}>
              {s.name}
            </option>
          ))}
        </Select>
      </div>

      {error && <p className="mt-4 text-sm text-clay">{error}</p>}

      <div className="mt-6">
        {!subjectId ? (
          <Card className="p-10 text-center">
            <Layers className="mx-auto h-10 w-10 text-slate/50" />
            <p className="mt-4 font-bold text-ink">{t("questionBank.chooseSubjectPrompt")}</p>
          </Card>
        ) : isLoadingQuestions ? (
          <div className="flex justify-center py-16">
            <Spinner className="h-8 w-8" />
          </div>
        ) : questions.length === 0 ? (
          <Card className="p-10 text-center">
            <p className="font-bold text-ink">{t("createExam.bankEmpty")}</p>
          </Card>
        ) : (
          <div className="space-y-2">
            {questions.map((q) => (
              <Card key={q.id} className="flex items-start justify-between gap-4 p-4">
                <div className="min-w-0">
                  <p className="font-bold text-ink">{q.questionText}</p>
                  <p className="mt-1 text-sm text-slate">
                    {t(`questionTypes.${q.questionType}`)} · {t("createExam.defaultMarksValue", { count: q.marks })}
                  </p>
                  {q.questionType !== "Essay" && q.questionType !== "ImageUpload" && q.choices.length > 0 && (
                    <ul className="mt-2 space-y-0.5">
                      {q.choices.map((c, index) => (
                        <li key={c.id} className={`text-sm ${c.isCorrect ? "font-bold text-pine" : "text-slate"}`}>
                          {q.questionType === "Order" ? `${index + 1}. ` : c.isCorrect ? "✓ " : "· "}
                          {c.choiceText}
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
                <div className="flex shrink-0 items-center gap-1.5">
                  {q.isUsedInExam ? (
                    <Badge tone="neutral">
                      <Lock className="ms-1 h-3 w-3" />
                      {t("questionBank.usedLocked")}
                    </Badge>
                  ) : (
                    <>
                      <button
                        onClick={() => setModalState(q)}
                        className="rounded p-1.5 text-slate hover:bg-ink/10 hover:text-ink"
                        title={t("questionBank.editQuestion")}
                      >
                        <Pencil className="h-4 w-4" />
                      </button>
                      <button
                        onClick={() => handleDelete(q)}
                        className="rounded p-1.5 text-slate hover:bg-clay/10 hover:text-clay"
                        title={t("courseManage.delete")}
                      >
                        <Trash2 className="h-4 w-4" />
                      </button>
                    </>
                  )}
                </div>
              </Card>
            ))}
          </div>
        )}
      </div>

      {modalState !== "none" && subjectId && (
        <QuestionFormModal
          subjectId={Number(subjectId)}
          question={modalState === "new" ? null : modalState}
          onClose={() => setModalState("none")}
          onSaved={loadQuestions}
        />
      )}
    </div>
  );
}
