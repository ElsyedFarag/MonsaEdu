import { apiClient } from "./client";
import type { ContactItem, ConversationSummary, MessageItem } from "../../types/message";

export async function fetchContacts() {
  const { data } = await apiClient.get<ContactItem[]>("/messages/contacts");
  return data;
}

export async function fetchMyConversations() {
  const { data } = await apiClient.get<ConversationSummary[]>("/messages/conversations");
  return data;
}

export async function startConversation(targetUserId: number) {
  const { data } = await apiClient.post<number>("/messages/conversations", { targetUserId });
  return data;
}

export async function fetchConversationMessages(conversationId: number, page = 1, pageSize = 30) {
  const { data } = await apiClient.get<MessageItem[]>(`/messages/conversations/${conversationId}/messages`, {
    params: { page, pageSize },
  });
  return data;
}

export async function sendMessage(conversationId: number, body: string | null, attachmentUrl?: string | null) {
  const { data } = await apiClient.post<MessageItem>(`/messages/conversations/${conversationId}/messages`, {
    body,
    attachmentUrl: attachmentUrl ?? null,
  });
  return data;
}

export async function markConversationRead(conversationId: number) {
  await apiClient.put(`/messages/conversations/${conversationId}/read`);
}

export async function fetchUnreadMessagesCount() {
  const { data } = await apiClient.get<number>("/messages/unread-count");
  return data;
}
