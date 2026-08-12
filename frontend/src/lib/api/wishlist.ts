import { apiClient } from "./client";
import type { CourseListItem } from "../../types/course";

export async function fetchMyWishlist() {
  const { data } = await apiClient.get<CourseListItem[]>("/wishlist");
  return data;
}

export async function fetchMyWishlistIds() {
  const { data } = await apiClient.get<number[]>("/wishlist/ids");
  return data;
}

export async function addToWishlist(courseId: number) {
  await apiClient.post(`/wishlist/${courseId}`);
}

export async function removeFromWishlist(courseId: number) {
  await apiClient.delete(`/wishlist/${courseId}`);
}
