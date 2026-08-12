export type PaymentMethod = "Card" | "Wallet" | "VodafoneCash" | "BankTransfer";
export type PaymentStatus = "Pending" | "Success" | "Failed" | "Refunded";

export interface SubscriptionPlan {
  id: number;
  name: string;
  durationMonths: number;
}

export interface InitiatePaymentPayload {
  courseId: number;
  planId: number;
  method: PaymentMethod;
  couponCode?: string;
  useWalletCredit?: boolean;
}

export interface InitiatePaymentResult {
  paymentId: number;
  originalAmount: number;
  discountAmount: number;
  referralCreditUsed: number;
  finalAmount: number;
  redirectUrl: string | null;
}

export interface PaymentStatusResult {
  id: number;
  status: PaymentStatus;
  courseId: number | null;
}

export interface PaymentHistoryItem {
  id: number;
  amount: number;
  method: PaymentMethod;
  status: PaymentStatus;
  invoiceNumber: string | null;
  createdAt: string;
  refundedAt: string | null;
  refundReason: string | null;
}

// عنصر قائمة المدفوعات للإدارة (تأكيد التحويل البنكي / الاسترجاع)
export interface AdminPaymentItem {
  id: number;
  studentName: string;
  courseTitle: string | null;
  amount: number;
  method: PaymentMethod;
  status: PaymentStatus;
  transactionRef: string | null;
  createdAt: string;
  refundedAt: string | null;
  refundReason: string | null;
}

export interface EnabledPaymentMethod {
  method: PaymentMethod;
  displayNameAr: string | null;
  instructions: string | null;
}

export type WithdrawStatus = "Pending" | "Approved" | "Rejected" | "Paid";

export interface TeacherEarnings {
  walletBalance: number;
  totalEarnings: number;
  pendingWithdrawals: number;
}

export interface WithdrawRequestItem {
  id: number;
  teacherId: number;
  teacherName: string;
  amount: number;
  method: string | null;
  status: WithdrawStatus;
  requestedAt: string;
}

export type DiscountType = "Percentage" | "Fixed";

export interface CouponItem {
  id: number;
  code: string;
  discountType: DiscountType;
  discountValue: number;
  courseId: number | null;
  courseTitle: string | null;
  maxUsage: number | null;
  usedCount: number;
  expiryDate: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface CreateCouponPayload {
  code: string;
  discountType: DiscountType;
  discountValue: number;
  courseId?: number | null;
  maxUsage?: number | null;
  expiryDate?: string | null;
}
