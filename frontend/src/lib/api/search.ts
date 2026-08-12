import { apiClient } from "./client";
import type { GlobalSearchResult } from "../../types/search";

export async function fetchGlobalSearch(term: string, signal?: AbortSignal) {
  const { data } = await apiClient.get<GlobalSearchResult>("/search", { params: { q: term }, signal });
  return data;
}
