export interface ContactItem {
  userId: number;
  fullName: string;
  profileImageUrl: string | null;
  role: string;
}

export interface ConversationSummary {
  conversationId: number;
  otherUserId: number;
  otherUserName: string;
  otherUserImageUrl: string | null;
  lastMessage: string | null;
  lastMessageAt: string | null;
  unreadCount: number;
}

export interface MessageItem {
  id: number;
  conversationId: number;
  senderId: number;
  senderName: string;
  senderImageUrl: string | null;
  body: string | null;
  attachmentUrl: string | null;
  isRead: boolean;
  sentAt: string;
}
