export interface SearchCourseResult {
  id: number;
  title: string;
  coverImageUrl: string | null;
  teacherName: string;
  subjectName: string;
}

export interface SearchTeacherResult {
  id: number;
  fullName: string;
  profileImageUrl: string | null;
  bio: string | null;
  averageRating: number;
}

export interface GlobalSearchResult {
  courses: SearchCourseResult[];
  teachers: SearchTeacherResult[];
}
