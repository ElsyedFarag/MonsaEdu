import { apiClient } from "./client";

export interface FeaturedTeacher {
  teacherId: number;
  fullName: string;
  bio: string | null;
  profileImageUrl: string | null;
  averageRating: number | null;
  reviewsCount: number;
  coursesCount: number;
}

export interface FeaturedReview {
  studentName: string;
  courseTitle: string;
  teacherName: string;
  rating: number;
  comment: string;
}

export async function fetchFeaturedTeachers() {
  const { data } = await apiClient.get<FeaturedTeacher[]>("/home/featured-teachers");
  return data;
}

export async function fetchFeaturedReviews() {
  const { data } = await apiClient.get<FeaturedReview[]>("/home/featured-reviews");
  return data;
}

export interface PlatformStats {
  studentsCount: number;
  teachersCount: number;
  coursesCount: number;
  subscriptionsCount: number;
}

export async function fetchPlatformStats() {
  const { data } = await apiClient.get<PlatformStats>("/home/platform-stats");
  return data;
}

export interface TeacherProfile {
  teacherId: number;
  fullName: string;
  bio: string | null;
  profileImageUrl: string | null;
  averageRating: number;
  reviewsCount: number;
  coursesCount: number;
}

export async function fetchTeacherProfile(teacherId: number) {
  const { data } = await apiClient.get<TeacherProfile>(`/home/teachers/${teacherId}`);
  return data;
}
