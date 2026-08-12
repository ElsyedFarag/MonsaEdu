import { apiClient } from "./client";
import type { MyReferralOverview } from "../../types/referral";

export async function fetchMyReferralOverview() {
  const { data } = await apiClient.get<MyReferralOverview>("/referrals/mine");
  return data;
}
