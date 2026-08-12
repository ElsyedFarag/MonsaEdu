import { apiClient } from "./client";
import type { SocialLoginPayload, SocialLoginResult, Role, TwoFactorStatus } from "../auth/types";

export interface MyProfile {
  userId: number;
  fullName: string;
  email: string | null;
  phone: string | null;
  profileImageUrl: string | null;
  isEmailVerified: boolean;
  isPhoneVerified: boolean;
  roles: Role[];
}

export async function fetchMyProfile() {
  const { data } = await apiClient.get<MyProfile>("/auth/me");
  return data;
}

export async function updateProfile(payload: { fullName: string; profileImageUrl?: string | null }) {
  await apiClient.put("/auth/profile", payload);
}

export async function changePassword(payload: { currentPassword: string; newPassword: string }) {
  await apiClient.post("/auth/change-password", payload);
}

export async function deleteMyAccount(password?: string) {
  await apiClient.post("/auth/delete-my-account", { password: password || null });
}

export interface UserSession {
  sessionId: string;
  deviceInfo: string | null;
  ipAddress: string | null;
  loginAt: string;
  lastActiveAt: string;
  isCurrentSession: boolean;
}

export async function fetchMySessions() {
  const { data } = await apiClient.get<UserSession[]>("/auth/sessions");
  return data;
}

export async function revokeSession(sessionId: string) {
  await apiClient.delete(`/auth/sessions/${sessionId}`);
}

export interface VerificationStatus {
  hasEmail: boolean;
  isEmailVerified: boolean;
  hasPhone: boolean;
  isPhoneVerified: boolean;
}

export async function fetchVerificationStatus() {
  const { data } = await apiClient.get<VerificationStatus>("/auth/verification-status");
  return data;
}

export async function sendEmailVerification() {
  await apiClient.post("/auth/send-email-verification");
}

export async function verifyEmail(code: string) {
  await apiClient.post("/auth/verify-email", { code });
}

export async function sendPhoneVerification() {
  await apiClient.post("/auth/send-phone-verification");
}

export async function verifyPhone(code: string) {
  await apiClient.post("/auth/verify-phone", { code });
}

export async function requestPasswordReset(email: string) {
  await apiClient.post("/auth/forgot-password", { email });
}

// مصادقة ثنائية (2FA) - إعدادات اختيارية من صفحة الملف الشخصي (إلزامية أصلًا لأدوار
// Admin/SuperAdmin/Teacher بغض النظر عن القيمة دي - راجع TwoFactorPolicy في الباك اند)
export async function fetchTwoFactorStatus() {
  const { data } = await apiClient.get<TwoFactorStatus>("/auth/2fa/status");
  return data;
}

export async function enableTwoFactor() {
  await apiClient.post("/auth/2fa/enable");
}

export async function disableTwoFactor() {
  await apiClient.post("/auth/2fa/disable");
}

export async function resetPassword(payload: { email: string; code: string; newPassword: string }) {
  await apiClient.post("/auth/reset-password", payload);
}

export async function socialLogin(payload: SocialLoginPayload) {
  const { data } = await apiClient.post<SocialLoginResult>("/auth/social-login", payload);
  return data;
}
