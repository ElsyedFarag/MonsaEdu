export interface ReviewItem {
  id: number;
  studentId: number;
  studentName: string;
  studentImageUrl: string | null;
  rating: number;
  comment: string | null;
  createdAt: string;
}

export interface CourseReviews {
  averageRating: number;
  totalCount: number;
  items: ReviewItem[];
}

export interface TeacherReviewItem {
  id: number;
  courseId: number;
  courseTitle: string;
  studentName: string;
  studentImageUrl: string | null;
  rating: number;
  comment: string | null;
  createdAt: string;
}

export interface TeacherReviews {
  averageRating: number;
  totalCount: number;
  items: TeacherReviewItem[];
}

export interface MyReview {
  id: number;
  rating: number;
  comment: string | null;
}
