import { apiClient } from "./client";
import type { AdminUser, AiUsageSummary, AuditLogItem, CourseForReview, DashboardStats, PendingParentLink, PendingTeacher } from "../../types/admin";
import type { AdItem, PaymentMethodSetting, PlatformSettings } from "../../types/adminSettings";
import type { Subject } from "../../types/course";

export async function fetchDashboardStats() {
  const { data } = await apiClient.get<DashboardStats>("/admin/dashboard");
  return data;
}

export async function fetchUsers(search?: string) {
  const { data } = await apiClient.get<AdminUser[]>("/admin/users", { params: { search } });
  return data;
}

export async function toggleUserActive(userId: number, isActive: boolean) {
  await apiClient.put(`/admin/users/${userId}/toggle-active`, null, { params: { isActive } });
}

export async function fetchPendingTeachers() {
  const { data } = await apiClient.get<PendingTeacher[]>("/admin/teachers/pending");
  return data;
}

export async function approveTeacher(teacherId: number, approve: boolean) {
  await apiClient.put(`/admin/teachers/${teacherId}/approve`, null, { params: { approve } });
}

export async function fetchPendingParentLinks() {
  const { data } = await apiClient.get<PendingParentLink[]>("/admin/parent-links/pending");
  return data;
}

export async function approveParentLink(linkId: number, approve: boolean) {
  await apiClient.put(`/admin/parent-links/${linkId}/approve`, null, { params: { approve } });
}

// ===== مراجعة المواد =====

export async function fetchCoursesForReview(pendingOnly?: boolean) {
  const { data } = await apiClient.get<CourseForReview[]>("/admin/courses", { params: { pendingOnly } });
  return data;
}

export async function publishCourse(courseId: number, publish: boolean) {
  await apiClient.put(`/admin/courses/${courseId}/publish`, null, { params: { publish } });
}

export async function fetchAuditLogs() {
  const { data } = await apiClient.get<AuditLogItem[]>("/admin/audit-logs");
  return data;
}

// استخدام وتكلفة ميزات الذكاء الاصطناعي (بند 3.14) - افتراضيًا آخر 30 يوم لو مفيش تواريخ محددة
export async function fetchAiUsageSummary(fromDate?: string, toDate?: string) {
  const { data } = await apiClient.get<AiUsageSummary>("/admin/ai-usage", { params: { fromDate, toDate } });
  return data;
}

// ===== المحافظات والمراكز =====

export async function createGovernorate(name: string) {
  const { data } = await apiClient.post<number>("/admin/governorates", { name });
  return data;
}

export async function updateGovernorate(id: number, name: string) {
  await apiClient.put(`/admin/governorates/${id}`, { name });
}

export async function deleteGovernorate(id: number) {
  await apiClient.delete(`/admin/governorates/${id}`);
}

export async function createCenter(governorateId: number, name: string) {
  const { data } = await apiClient.post<number>("/admin/centers", { governorateId, name });
  return data;
}

export async function updateCenter(id: number, governorateId: number, name: string) {
  await apiClient.put(`/admin/centers/${id}`, { governorateId, name });
}

export async function deleteCenter(id: number) {
  await apiClient.delete(`/admin/centers/${id}`);
}

// ===== المواد الدراسية =====

export async function fetchAdminSubjects(gradeId: number) {
  const { data } = await apiClient.get<Subject[]>("/admin/subjects", { params: { gradeId } });
  return data;
}

export async function createSubject(name: string, gradeId: number) {
  const { data } = await apiClient.post<number>("/admin/subjects", { name, gradeId });
  return data;
}

export async function updateSubject(id: number, name: string, gradeId: number) {
  await apiClient.put(`/admin/subjects/${id}`, { name, gradeId });
}

export async function deleteSubject(id: number) {
  await apiClient.delete(`/admin/subjects/${id}`);
}

// ===== وسائل الدفع =====

export async function fetchPaymentMethodSettings() {
  const { data } = await apiClient.get<PaymentMethodSetting[]>("/admin/payment-methods");
  return data;
}

export async function updatePaymentMethodSetting(setting: PaymentMethodSetting) {
  await apiClient.put("/admin/payment-methods", setting);
}

// ===== إعدادات عامة للمنصة =====

export async function fetchPlatformSettings() {
  const { data } = await apiClient.get<PlatformSettings>("/admin/settings/platform");
  return data;
}

export async function updatePlatformSettings(settings: PlatformSettings) {
  await apiClient.put("/admin/settings/platform", settings);
}

// ===== الإعلانات =====

export async function fetchAds() {
  const { data } = await apiClient.get<AdItem[]>("/admin/ads");
  return data;
}

export async function createAd(ad: Omit<AdItem, "id">) {
  const { data } = await apiClient.post<number>("/admin/ads", ad);
  return data;
}

export async function updateAd(id: number, ad: Omit<AdItem, "id">) {
  await apiClient.put(`/admin/ads/${id}`, ad);
}

export async function deleteAd(id: number) {
  await apiClient.delete(`/admin/ads/${id}`);
}
