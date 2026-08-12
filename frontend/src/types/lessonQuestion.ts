export type LessonQuestionSortBy = "Newest" | "MostUpvoted" | "UnresolvedFirst";

export interface LessonQuestionReply {
  id: number;
  userId: number;
  userFullName: string;
  userImageUrl: string | null;
  isFromTeacher: boolean;
  body: string;
  createdAt: string;
  upvotesCount: number;
  isUpvotedByMe: boolean;
}

export interface LessonQuestion {
  id: number;
  userId: number;
  userFullName: string;
  userImageUrl: string | null;
  body: string;
  isResolved: boolean;
  createdAt: string;
  upvotesCount: number;
  isUpvotedByMe: boolean;
  replies: LessonQuestionReply[];
}

export interface LessonQuestionsResult {
  totalCount: number;
  items: LessonQuestion[];
}

export interface ToggleUpvoteResult {
  upvotesCount: number;
  isUpvotedByMe: boolean;
}
