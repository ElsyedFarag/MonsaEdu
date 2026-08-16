import { apiClient } from "./client";
import type { CourseDetails, CourseListItem, FeaturedCourse } from "../../types/course";

export interface CourseFilters {
  gradeId?: number;
  subjectId?: number;
  teacherId?: number;
  search?: string;
  page?: number;
  pageSize?: number;
}

export async function fetchCourses(filters: CourseFilters = {}) {
  const { data } = await apiClient.get<CourseListItem[]>("/courses", { params: filters });
  return data;
}

export async function fetchFeaturedCourses(count = 6) {
  const { data } = await apiClient.get<FeaturedCourse[]>("/courses/featured", { params: { count } });
  return data;
}

export async function fetchCourseById(id: number) {
  const { data } = await apiClient.get<CourseDetails>(`/courses/${id}`);
  return data;
}
