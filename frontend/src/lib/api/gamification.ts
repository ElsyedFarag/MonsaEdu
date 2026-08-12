import { apiClient } from "./client";
import type { Badge, Leaderboard, MyGamificationSummary, PointsHistory } from "../../types/gamification";

export async function fetchMyGamificationSummary() {
  const { data } = await apiClient.get<MyGamificationSummary>("/gamification/me");
  return data;
}

export async function fetchLeaderboard(byGrade = true, top = 50) {
  const { data } = await apiClient.get<Leaderboard>("/gamification/leaderboard", {
    params: { byGrade, top },
  });
  return data;
}

export async function fetchMyPointsHistory(page = 1, pageSize = 20) {
  const { data } = await apiClient.get<PointsHistory>("/gamification/points-history", {
    params: { page, pageSize },
  });
  return data;
}

export async function fetchAllBadges() {
  const { data } = await apiClient.get<Badge[]>("/gamification/badges");
  return data;
}
