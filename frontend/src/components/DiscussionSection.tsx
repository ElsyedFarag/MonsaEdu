import { type FormEvent, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import {
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ChevronUp,
  MessageCircleQuestion,
  ShieldCheck,
  ThumbsUp,
  Trash2,
} from "lucide-react";
import {
  askLessonQuestion,
  deleteLessonQuestion,
  deleteLessonQuestionReply,
  fetchLessonQuestions,
  replyToLessonQuestion,
  resolveLessonQuestion,
  toggleQuestionUpvote,
  toggleReplyUpvote,
} from "../lib/api/lessonQuestions";
import { askCourseQuestion, fetchCourseQuestions } from "../lib/api/courseQuestions";
import { getApiErrorMessage } from "../lib/api/client";
import { useAuth } from "../lib/auth/useAuth";
import { subscribeToDiscussion } from "../lib/realtime/lessonQaHub";
import type { LessonQuestion, LessonQuestionSortBy } from "../types/lessonQuestion";
import { Card } from "./ui/Card";
import { Button } from "./ui/Button";
import { Textarea } from "./ui/Textarea";
import { Spinner } from "./ui/Spinner";
import { Badge } from "./ui/Badge";

const PAGE_SIZE = 10;

type DiscussionScope = { type: "lesson"; lessonId: number } | { type: "course"; courseId: number };

function Avatar({ name }: { name: string }) {
  return (
    <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-full bg-marker/20 font-display font-bold text-ink">
      {name.charAt(0)}
    </span>
  );
}

function UpvoteButton({
  count,
  isUpvoted,
  onToggle,
  isBusy,
}: {
  count: number;
  isUpvoted: boolean;
  onToggle: () => void;
  isBusy: boolean;
}) {
  return (
    <button
      type="button"
      onClick={onToggle}
      disabled={isBusy}
      className={
        "flex items-center gap-1 rounded-full border px-2.5 py-1 text-sm font-bold transition-colors " +
        (isUpvoted ? "border-marker-dark bg-marker/15 text-marker-dark" : "border-ink/15 text-slate hover:text-ink")
      }
    >
      <ThumbsUp className="h-3.5 w-3.5" />
      {count}
    </button>
  );
}

export function DiscussionSection({ scope }: { scope: DiscussionScope }) {
  const { t, i18n } = useTranslation();
  const { isAuthenticated, user } = useAuth();
  const isTeacher = user?.roles.includes("Teacher") ?? false;
  const isStaff = (user?.roles.includes("Admin") || user?.roles.includes("SuperAdmin")) ?? false;

  const scopeId = scope.type === "lesson" ? scope.lessonId : scope.courseId;

  const timeLabel = (iso: string) =>
    new Date(iso).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US", {
      year: "numeric",
      month: "long",
      day: "numeric",
    });

  const [questions, setQuestions] = useState<LessonQuestion[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [sortBy, setSortBy] = useState<LessonQuestionSortBy>("Newest");
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [newQuestion, setNewQuestion] = useState("");
  const [isAsking, setIsAsking] = useState(false);

  const [openRepliesFor, setOpenRepliesFor] = useState<Set<number>>(new Set());
  const [replyDrafts, setReplyDrafts] = useState<Record<number, string>>({});
  const [isReplying, setIsReplying] = useState<number | null>(null);
  const [busyUpvote, setBusyUpvote] = useState<string | null>(null);

  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE));

  const load = () => {
    const fetcher = scope.type === "lesson" ? fetchLessonQuestions(scope.lessonId, { sortBy, page, pageSize: PAGE_SIZE }) : fetchCourseQuestions(scope.courseId, { sortBy, page, pageSize: PAGE_SIZE });
    return fetcher.then((result) => {
      setQuestions(result.items);
      setTotalCount(result.totalCount);
    });
  };

  useEffect(() => {
    setIsLoading(true);
    load()
      .catch(() => {})
      .finally(() => setIsLoading(false));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [scope.type, scopeId, sortBy, page]);

  // الانضمام لمجموعة النقاش الفورية عشان أي سؤال/رد/تصويت جديد يظهر من غير Refresh يدوي
  useEffect(() => {
    const unsubscribe = subscribeToDiscussion(scope.type, scopeId, (event) => {
      switch (event.type) {
        case "newQuestion":
          // بنضيف السؤال الجديد بس لو إحنا في أول صفحة والترتيب بالأحدث - غير كده بنكتفي
          // بتحديث العداد الكلي عشان الترتيب/الترقيم ميتخبطش
          if (page === 1 && sortBy === "Newest") {
            setQuestions((prev) => [event.question, ...prev].slice(0, PAGE_SIZE));
          }
          setTotalCount((prev) => prev + 1);
          break;
        case "newReply":
          setQuestions((prev) =>
            prev.map((q) =>
              q.id === event.questionId
                ? { ...q, isResolved: event.reply.questionIsResolved, replies: [...q.replies, event.reply] }
                : q,
            ),
          );
          break;
        case "questionResolved":
          setQuestions((prev) => prev.map((q) => (q.id === event.questionId ? { ...q, isResolved: event.isResolved } : q)));
          break;
        case "questionDeleted":
          setQuestions((prev) => prev.filter((q) => q.id !== event.questionId));
          setTotalCount((prev) => Math.max(0, prev - 1));
          break;
        case "replyDeleted":
          setQuestions((prev) =>
            prev.map((q) => (q.id === event.questionId ? { ...q, replies: q.replies.filter((r) => r.id !== event.replyId) } : q)),
          );
          break;
        case "questionUpvoted":
          setQuestions((prev) => prev.map((q) => (q.id === event.questionId ? { ...q, upvotesCount: event.upvotesCount } : q)));
          break;
        case "replyUpvoted":
          setQuestions((prev) =>
            prev.map((q) =>
              q.id === event.questionId
                ? { ...q, replies: q.replies.map((r) => (r.id === event.replyId ? { ...r, upvotesCount: event.upvotesCount } : r)) }
                : q,
            ),
          );
          break;
      }
    });

    return unsubscribe;
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [scope.type, scopeId, page, sortBy]);

  const handleAsk = async (e: FormEvent) => {
    e.preventDefault();
    if (!newQuestion.trim()) return;
    setError(null);
    setIsAsking(true);
    try {
      if (scope.type === "lesson") await askLessonQuestion(scope.lessonId, newQuestion.trim());
      else await askCourseQuestion(scope.courseId, newQuestion.trim());
      setNewQuestion("");
      if (page === 1 && sortBy === "Newest") await load();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsAsking(false);
    }
  };

  const toggleReplies = (questionId: number) => {
    setOpenRepliesFor((prev) => {
      const next = new Set(prev);
      if (next.has(questionId)) next.delete(questionId);
      else next.add(questionId);
      return next;
    });
  };

  const handleReply = async (questionId: number) => {
    const body = (replyDrafts[questionId] ?? "").trim();
    if (!body) return;
    setError(null);
    setIsReplying(questionId);
    try {
      await replyToLessonQuestion(questionId, body);
      setReplyDrafts((prev) => ({ ...prev, [questionId]: "" }));
      setOpenRepliesFor((prev) => new Set(prev).add(questionId));
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsReplying(null);
    }
  };

  const handleToggleResolved = async (question: LessonQuestion) => {
    try {
      await resolveLessonQuestion(question.id, !question.isResolved);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleDeleteQuestion = async (questionId: number) => {
    if (!window.confirm(t("lessonQuestions.confirmDeleteQuestion"))) return;
    try {
      await deleteLessonQuestion(questionId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleDeleteReply = async (replyId: number) => {
    if (!window.confirm(t("lessonQuestions.confirmDeleteReply"))) return;
    try {
      await deleteLessonQuestionReply(replyId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  const handleToggleQuestionUpvote = async (question: LessonQuestion) => {
    const key = `q-${question.id}`;
    setBusyUpvote(key);
    try {
      const result = await toggleQuestionUpvote(question.id);
      setQuestions((prev) =>
        prev.map((q) => (q.id === question.id ? { ...q, upvotesCount: result.upvotesCount, isUpvotedByMe: result.isUpvotedByMe } : q)),
      );
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setBusyUpvote(null);
    }
  };

  const handleToggleReplyUpvote = async (questionId: number, replyId: number) => {
    const key = `r-${replyId}`;
    setBusyUpvote(key);
    try {
      const result = await toggleReplyUpvote(replyId);
      setQuestions((prev) =>
        prev.map((q) =>
          q.id === questionId
            ? {
                ...q,
                replies: q.replies.map((r) =>
                  r.id === replyId ? { ...r, upvotesCount: result.upvotesCount, isUpvotedByMe: result.isUpvotedByMe } : r,
                ),
              }
            : q,
        ),
      );
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setBusyUpvote(null);
    }
  };

  return (
    <section className="mt-10">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <MessageCircleQuestion className="h-5 w-5 text-marker-dark" />
          <h2 className="font-display text-xl font-bold text-ink">
            {t(scope.type === "lesson" ? "lessonQuestions.title" : "lessonQuestions.courseTitle")}
          </h2>
        </div>

        {questions.length > 0 && (
          <select
            value={sortBy}
            onChange={(e) => {
              setSortBy(e.target.value as LessonQuestionSortBy);
              setPage(1);
            }}
            className="rounded-lg border border-ink/15 bg-surface px-3 py-1.5 text-sm text-ink focus:outline-none focus:ring-2 focus:ring-marker/60"
          >
            <option value="Newest">{t("lessonQuestions.sortNewest")}</option>
            <option value="MostUpvoted">{t("lessonQuestions.sortMostUpvoted")}</option>
            <option value="UnresolvedFirst">{t("lessonQuestions.sortUnresolvedFirst")}</option>
          </select>
        )}
      </div>

      {isAuthenticated ? (
        <Card className="mt-4 p-5">
          <form onSubmit={handleAsk} className="space-y-3">
            <Textarea
              value={newQuestion}
              onChange={(e) => setNewQuestion(e.target.value)}
              placeholder={t(scope.type === "lesson" ? "lessonQuestions.askPlaceholder" : "lessonQuestions.askCoursePlaceholder")}
              rows={3}
            />
            {error && <p className="text-sm text-clay">{error}</p>}
            <Button type="submit" size="sm" isLoading={isAsking} disabled={!newQuestion.trim()}>
              {t("lessonQuestions.ask")}
            </Button>
          </form>
        </Card>
      ) : (
        <p className="mt-3 text-sm text-slate">{t("lessonQuestions.loginToAsk")}</p>
      )}

      <div className="mt-5 space-y-3">
        {isLoading ? (
          <div className="flex justify-center py-6">
            <Spinner />
          </div>
        ) : questions.length === 0 ? (
          <p className="text-slate">{t("lessonQuestions.none")}</p>
        ) : (
          questions.map((q) => {
            const isMine = user?.userId === q.userId;
            const canModerate = isTeacher || isStaff;
            const repliesOpen = openRepliesFor.has(q.id);

            return (
              <Card key={q.id} className="p-4">
                <div className="flex items-start justify-between gap-3">
                  <div className="flex flex-1 gap-3">
                    <Avatar name={q.userFullName} />
                    <div className="flex-1">
                      <div className="flex flex-wrap items-center gap-2">
                        <p className="font-bold text-ink">{q.userFullName}</p>
                        {q.isResolved && <Badge tone="success">{t("lessonQuestions.resolved")}</Badge>}
                        <p className="text-xs text-slate">{timeLabel(q.createdAt)}</p>
                      </div>
                      <p className="mt-1 leading-relaxed text-ink/80">{q.body}</p>
                    </div>
                  </div>
                  {(isMine || canModerate) && (
                    <button
                      type="button"
                      onClick={() => handleDeleteQuestion(q.id)}
                      className="shrink-0 text-slate/60 hover:text-clay"
                      title={t("lessonQuestions.deleteQuestion")}
                    >
                      <Trash2 className="h-4 w-4" />
                    </button>
                  )}
                </div>

                <div className="mt-3 flex flex-wrap items-center gap-3">
                  <UpvoteButton
                    count={q.upvotesCount}
                    isUpvoted={q.isUpvotedByMe}
                    onToggle={() => handleToggleQuestionUpvote(q)}
                    isBusy={busyUpvote === `q-${q.id}`}
                  />
                  {q.replies.length > 0 && (
                    <button
                      type="button"
                      onClick={() => toggleReplies(q.id)}
                      className="flex items-center gap-1 text-sm font-bold text-marker-dark hover:underline"
                    >
                      {repliesOpen ? <ChevronUp className="h-4 w-4" /> : <ChevronDown className="h-4 w-4" />}
                      {repliesOpen ? t("lessonQuestions.hideReplies") : t("lessonQuestions.showReplies", { count: q.replies.length })}
                    </button>
                  )}
                  {canModerate && (
                    <button
                      type="button"
                      onClick={() => handleToggleResolved(q)}
                      className="text-sm font-bold text-slate hover:text-ink hover:underline"
                    >
                      {q.isResolved ? t("lessonQuestions.markUnresolved") : t("lessonQuestions.markResolved")}
                    </button>
                  )}
                </div>

                {repliesOpen && q.replies.length > 0 && (
                  <div className="mt-3 space-y-3 border-t border-ink/10 pt-3 ps-4">
                    {q.replies.map((r) => (
                      <div key={r.id} className="flex gap-3">
                        <Avatar name={r.userFullName} />
                        <div className="flex-1">
                          <div className="flex items-center gap-2">
                            <p className="font-bold text-ink">{r.userFullName}</p>
                            {r.isFromTeacher && (
                              <Badge tone="success">
                                <ShieldCheck className="me-1 h-3 w-3" />
                                {t("lessonQuestions.teacherBadge")}
                              </Badge>
                            )}
                            <p className="text-xs text-slate">{timeLabel(r.createdAt)}</p>
                          </div>
                          <p className="mt-1 leading-relaxed text-ink/80">{r.body}</p>
                          <div className="mt-1.5">
                            <UpvoteButton
                              count={r.upvotesCount}
                              isUpvoted={r.isUpvotedByMe}
                              onToggle={() => handleToggleReplyUpvote(q.id, r.id)}
                              isBusy={busyUpvote === `r-${r.id}`}
                            />
                          </div>
                        </div>
                        {(user?.userId === r.userId || canModerate) && (
                          <button
                            type="button"
                            onClick={() => handleDeleteReply(r.id)}
                            className="text-slate/60 hover:text-clay"
                            title={t("lessonQuestions.deleteReply")}
                          >
                            <Trash2 className="h-4 w-4" />
                          </button>
                        )}
                      </div>
                    ))}
                  </div>
                )}

                {isAuthenticated && (
                  <div className="mt-3 flex items-start gap-2 border-t border-ink/10 pt-3">
                    <Textarea
                      value={replyDrafts[q.id] ?? ""}
                      onChange={(e) => setReplyDrafts((prev) => ({ ...prev, [q.id]: e.target.value }))}
                      placeholder={t("lessonQuestions.replyPlaceholder")}
                      rows={1}
                      className="flex-1"
                    />
                    <Button
                      size="sm"
                      variant="ghost"
                      isLoading={isReplying === q.id}
                      disabled={!(replyDrafts[q.id] ?? "").trim()}
                      onClick={() => handleReply(q.id)}
                    >
                      {t("lessonQuestions.reply")}
                    </Button>
                  </div>
                )}
              </Card>
            );
          })
        )}
      </div>

      {totalPages > 1 && (
        <div className="mt-5 flex items-center justify-center gap-3">
          <button
            type="button"
            onClick={() => setPage((p) => Math.max(1, p - 1))}
            disabled={page <= 1}
            className="flex items-center gap-1 rounded-lg border border-ink/15 px-3 py-1.5 text-sm font-bold text-ink disabled:opacity-40"
          >
            <ChevronRight className="h-4 w-4 rtl:hidden" />
            <ChevronLeft className="hidden h-4 w-4 rtl:block" />
            {t("lessonQuestions.previousPage")}
          </button>
          <span className="text-sm text-slate">{t("lessonQuestions.pageOf", { page, totalPages })}</span>
          <button
            type="button"
            onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
            disabled={page >= totalPages}
            className="flex items-center gap-1 rounded-lg border border-ink/15 px-3 py-1.5 text-sm font-bold text-ink disabled:opacity-40"
          >
            {t("lessonQuestions.nextPage")}
            <ChevronLeft className="h-4 w-4 rtl:hidden" />
            <ChevronRight className="hidden h-4 w-4 rtl:block" />
          </button>
        </div>
      )}
    </section>
  );
}
