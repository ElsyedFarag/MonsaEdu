export type ReferralStatus = "Pending" | "Rewarded" | "Cancelled";

export interface ReferralItem {
  id: number;
  referredFullName: string;
  status: ReferralStatus;
  createdAt: string;
  rewardedAt: string | null;
  rewardAmount: number | null;
}

export interface MyReferralOverview {
  referralCode: string;
  walletBalance: number;
  referralSystemEnabled: boolean;
  referrerRewardAmount: number;
  referredDiscountPercentage: number;
  totalReferred: number;
  totalRewarded: number;
  referrals: ReferralItem[];
}
