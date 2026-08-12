export type NotificationChannel = "Email" | "SMS" | "Push" | "WhatsApp" | "InApp";

export interface NotificationItem {
  id: number;
  title: string;
  body: string | null;
  channel: NotificationChannel;
  isRead: boolean;
  createdAt: string;
}

export interface NotificationPreferences {
  emailEnabled: boolean;
  smsEnabled: boolean;
  whatsAppEnabled: boolean;
  pushEnabled: boolean;
}
