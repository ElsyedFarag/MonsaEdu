import { apiClient } from "./client";
import { downloadFile } from "./download";
import type {
  AdminPaymentItem,
  CouponItem,
  CreateCouponPayload,
  EnabledPaymentMethod,
  InitiatePaymentPayload,
  InitiatePaymentResult,
  PaymentHistoryItem,
  PaymentStatus,
  PaymentStatusResult,
  TeacherEarnings,
  WithdrawRequestItem,
  WithdrawStatus,
} from "../../types/payment";

export async function fetchEnabledPaymentMethods() {
  const { data } = await apiClient.get<EnabledPaymentMethod[]>("/lookups/payment-methods");
  return data;
}

export async function initiatePayment(payload: InitiatePaymentPayload) {
  const { data } = await apiClient.post<InitiatePaymentResult>("/payments/initiate", payload);
  return data;
}

// تأكيد الدفع الفعلي بيحصل من سيرفر بوابة الدفع نفسه (Webhook موقّع بـ HMAC)، مش من المتصفح -
// هنا بس بنسأل عن حالة الدفع بعد ما المستخدم يرجع من صفحة الدفع، لحد ما التأكيد يوصل
export async function fetchPaymentStatus(paymentId: number) {
  const { data } = await apiClient.get<PaymentStatusResult>(`/payments/${paymentId}/status`);
  return data;
}

export async function fetchMyPayments() {
  const { data } = await apiClient.get<PaymentHistoryItem[]>("/payments/my-payments");
  return data;
}

export async function downloadInvoice(paymentId: number, invoiceNumber: string) {
  await downloadFile(`/payments/${paymentId}/invoice`, undefined, `${invoiceNumber}.pdf`);
}

// ===== إدارة المدفوعات (إدارة بس) =====

// قائمة كل عمليات الدفع، اختياريًا مفلترة بالحالة - أساسًا لتأكيد التحويلات البنكية المعلّقة واسترجاع العمليات الناجحة
export async function fetchAllPayments(status?: PaymentStatus) {
  const { data } = await apiClient.get<AdminPaymentItem[]>("/payments", { params: { status } });
  return data;
}

// تأكيد يدوي لعملية تحويل بنكي بعد التأكد من وصول الفلوس فعليًا (أو رفضها لو مش صحيحة)
export async function confirmOfflinePayment(id: number, referenceNote: string, success: boolean) {
  await apiClient.post(`/payments/${id}/confirm-offline`, { referenceNote, success });
}

// استرجاع قيمة عملية دفع ناجحة - بيلغي الاشتراك المرتبط بيها ويسترجع نصيب المدرس من محفظته
export async function refundPayment(id: number, reason: string) {
  await apiClient.post(`/payments/${id}/refund`, { reason });
}

// ===== أرباح المدرس وطلبات السحب =====

export async function fetchMyEarnings() {
  const { data } = await apiClient.get<TeacherEarnings>("/payments/my-earnings");
  return data;
}

export interface RequestWithdrawPayload {
  amount: number;
  method: string;
  accountDetails: string;
}

export async function requestWithdraw(payload: RequestWithdrawPayload) {
  const { data } = await apiClient.post<number>("/payments/withdrawals", payload);
  return data;
}

// للإدارة بس - عرض كل طلبات السحب (اختياريًا مفلترة بالحالة)
export async function fetchWithdrawRequests(status?: WithdrawStatus) {
  const { data } = await apiClient.get<WithdrawRequestItem[]>("/payments/withdrawals", { params: { status } });
  return data;
}

// للإدارة بس - الموافقة/الرفض/تحديد الدفع الفعلي لطلب سحب
export async function processWithdraw(id: number, newStatus: WithdrawStatus) {
  await apiClient.put(`/payments/withdrawals/${id}/process`, null, { params: { newStatus } });
}

// ===== الكوبونات (إدارة بس) =====

export async function fetchCoupons() {
  const { data } = await apiClient.get<CouponItem[]>("/payments/coupons");
  return data;
}

export async function createCoupon(payload: CreateCouponPayload) {
  const { data } = await apiClient.post<number>("/payments/coupons", payload);
  return data;
}

export async function toggleCouponActive(id: number, isActive: boolean) {
  await apiClient.put(`/payments/coupons/${id}/toggle-active`, null, { params: { isActive } });
}
