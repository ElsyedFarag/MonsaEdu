import { apiClient } from "./client";
import type { MySubscription } from "../../types/subscription";

export async function fetchMySubscriptions() {
  const { data } = await apiClient.get<MySubscription[]>("/courses/mine");
  return data;
}
