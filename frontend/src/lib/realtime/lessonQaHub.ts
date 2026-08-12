import { getChatConnection } from "./chatHub";
import type { LessonQuestion, LessonQuestionReply } from "../../types/lessonQuestion";

// نفس اتصال SignalR الواحد المستخدم في الشات (ChatHub بيخدم أكتر من نوع حدث)، هنا بنضيف
// انضمام/مغادرة لمجموعة نقاش درس أو مادة معيّنة، وبنستمع لأحداث النقاش الفورية

export type LessonQaEvent =
  | { type: "newQuestion"; question: LessonQuestion }
  | { type: "newReply"; questionId: number; reply: LessonQuestionReply & { questionIsResolved: boolean } }
  | { type: "questionResolved"; questionId: number; isResolved: boolean }
  | { type: "questionDeleted"; questionId: number }
  | { type: "replyDeleted"; questionId: number; replyId: number }
  | { type: "questionUpvoted"; questionId: number; upvotesCount: number }
  | { type: "replyUpvoted"; questionId: number; replyId: number; upvotesCount: number };

function newQuestionFromPayload(p: any): LessonQuestion {
  return {
    id: p.id,
    userId: p.userId,
    userFullName: p.userFullName,
    userImageUrl: p.userImageUrl,
    body: p.body,
    isResolved: p.isResolved,
    createdAt: p.createdAt,
    upvotesCount: p.upvotesCount ?? 0,
    isUpvotedByMe: false,
    replies: [],
  };
}

function newReplyFromPayload(p: any): LessonQuestionReply & { questionIsResolved: boolean } {
  return {
    id: p.id,
    userId: p.userId,
    userFullName: p.userFullName,
    userImageUrl: p.userImageUrl,
    isFromTeacher: p.isFromTeacher,
    body: p.body,
    createdAt: p.createdAt,
    upvotesCount: p.upvotesCount ?? 0,
    isUpvotedByMe: false,
    questionIsResolved: p.questionIsResolved,
  };
}

// scope: "lesson" أو "course" - بيحدد أي مجموعة SignalR ننضم لها وأي حدث نستمع له
export function subscribeToDiscussion(
  scope: "lesson" | "course",
  id: number,
  onEvent: (event: LessonQaEvent) => void,
) {
  const conn = getChatConnection();
  const joinMethod = scope === "lesson" ? "JoinLessonDiscussion" : "JoinCourseDiscussion";
  const leaveMethod = scope === "lesson" ? "LeaveLessonDiscussion" : "LeaveCourseDiscussion";

  // بننضم للمجموعة أول ما الاتصال يبقى جاهز (لو لسه بيتصل، بننضم أول ما يخلص)
  const join = () => conn.invoke(joinMethod, id).catch(() => {});
  if (conn.state === "Connected") join();
  conn.onreconnected(join);

  const handleNewQuestion = (p: any) => onEvent({ type: "newQuestion", question: newQuestionFromPayload(p) });
  const handleNewReply = (p: any) => onEvent({ type: "newReply", questionId: p.questionId, reply: newReplyFromPayload(p) });
  const handleResolved = (p: any) => onEvent({ type: "questionResolved", questionId: p.questionId, isResolved: p.isResolved });
  const handleQuestionDeleted = (p: any) => onEvent({ type: "questionDeleted", questionId: p.questionId });
  const handleReplyDeleted = (p: any) => onEvent({ type: "replyDeleted", questionId: p.questionId, replyId: p.replyId });
  const handleQuestionUpvoted = (p: any) => onEvent({ type: "questionUpvoted", questionId: p.questionId, upvotesCount: p.upvotesCount });
  const handleReplyUpvoted = (p: any) =>
    onEvent({ type: "replyUpvoted", questionId: p.questionId, replyId: p.replyId, upvotesCount: p.upvotesCount });

  conn.on("newQuestion", handleNewQuestion);
  conn.on("newReply", handleNewReply);
  conn.on("questionResolved", handleResolved);
  conn.on("questionDeleted", handleQuestionDeleted);
  conn.on("replyDeleted", handleReplyDeleted);
  conn.on("questionUpvoted", handleQuestionUpvoted);
  conn.on("replyUpvoted", handleReplyUpvoted);

  return () => {
    conn.off("newQuestion", handleNewQuestion);
    conn.off("newReply", handleNewReply);
    conn.off("questionResolved", handleResolved);
    conn.off("questionDeleted", handleQuestionDeleted);
    conn.off("replyDeleted", handleReplyDeleted);
    conn.off("questionUpvoted", handleQuestionUpvoted);
    conn.off("replyUpvoted", handleReplyUpvoted);
    conn.invoke(leaveMethod, id).catch(() => {});
  };
}
