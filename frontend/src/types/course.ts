export interface CourseListItem {
  id: number;
  title: string;
  price: number;
  coverImageUrl: string | null;
  teacherName: string;
  subjectName: string;
  gradeName: string;
  isPublished: boolean;
  averageRating: number;
  reviewsCount: number;
}

// شكل مادة في قسم "الأكثر طلبًا" بالصفحة الرئيسية - زي CourseListItem بالظبط بس بدون isPublished
// (المصدر بيرجّع مواد منشورة بس أصلًا) ومع subscribersCount اللي بيتحدد بيه الترتيب
export interface FeaturedCourse {
  id: number;
  title: string;
  price: number;
  coverImageUrl: string | null;
  teacherName: string;
  subjectName: string;
  gradeName: string;
  averageRating: number;
  reviewsCount: number;
  subscribersCount: number;
}

export interface LessonSummary {
  id: number;
  title: string;
  durationSeconds: number | null;
  orderIndex: number;
  isFreePreview: boolean;
}

export interface CourseDetails {
  id: number;
  title: string;
  description: string | null;
  coverImageUrl: string | null;
  price: number;
  teacherId: number;
  teacherName: string;
  subjectId: number;
  subjectName: string;
  gradeId: number;
  gradeName: string;
  isPublished: boolean;
  averageRating: number;
  reviewsCount: number;
  lessons: LessonSummary[];
}

export interface CourseLessonForStudent {
  id: number;
  title: string;
  durationSeconds: number | null;
  orderIndex: number;
  isFreePreview: boolean;
  canWatch: boolean;
  isCompleted: boolean;
}

export interface LessonProgressItem {
  lessonId: number;
  title: string;
  orderIndex: number;
  isCompleted: boolean;
  lastPositionSeconds: number;
  durationSeconds: number | null;
}

export interface CourseProgress {
  courseId: number;
  totalLessons: number;
  completedLessons: number;
  completionPercentage: number;
  lessons: LessonProgressItem[];
}

export interface LessonFile {
  id: number;
  fileUrl: string;
  fileName: string | null;
  fileType: string | null;
}

export interface LessonWatch {
  id: number;
  title: string;
  videoUrl: string | null;
  durationSeconds: number | null;
  isFreePreview: boolean;
  courseId: number;
  courseTitle: string;
  previousLessonId: number | null;
  nextLessonId: number | null;
  files: LessonFile[];
  lastPositionSeconds: number;
  isCompleted: boolean;
}

export interface Grade {
  id: number;
  name: string;
  level: number;
}

export interface Subject {
  id: number;
  name: string;
  gradeId: number;
}
