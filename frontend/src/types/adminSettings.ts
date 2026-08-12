export type PaymentMethodCode = "Card" | "Wallet" | "VodafoneCash" | "BankTransfer";

export interface PaymentMethodSetting {
  method: PaymentMethodCode;
  isEnabled: boolean;
  displayNameAr: string | null;
  instructions: string | null;
}

export interface PlatformSettings {
  teacherRevenueSharePercentage: number;
  // تفعيل/تعطيل ميزات الذكاء الاصطناعي المتقدمة من لوحة تحكم الأدمن (بند 3.14 في وثيقة
  // المتطلبات) - إضافة على المفتاح الأساسي في appsettings.json (مفتاح API)، مش بديل عنه
  educationalContentAiEnabled: boolean;
  studyAssistantAiEnabled: boolean;
}

export interface AdItem {
  id: number;
  title: string;
  imageUrl: string | null;
  linkUrl: string | null;
  isActive: boolean;
  displayOrder: number;
  startDate: string | null;
  endDate: string | null;
}
