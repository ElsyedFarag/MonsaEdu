import { type FormEvent, useEffect, useMemo, useRef, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ArrowLeft, ArrowRight, MessageCircle, Plus, Send } from "lucide-react";
import {
  fetchContacts,
  fetchConversationMessages,
  fetchMyConversations,
  markConversationRead,
  sendMessage,
  startConversation,
} from "../../lib/api/messages";
import { getApiErrorMessage } from "../../lib/api/client";
import { onNewMessage } from "../../lib/realtime/chatHub";
import { useAuth } from "../../lib/auth/useAuth";
import type { ContactItem, ConversationSummary, MessageItem } from "../../types/message";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";
import { Modal } from "../../components/ui/Modal";

function NewConversationModal({ onClose, onStarted }: { onClose: () => void; onStarted: (conversationId: number) => void }) {
  const { t } = useTranslation();
  const [contacts, setContacts] = useState<ContactItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    fetchContacts()
      .then(setContacts)
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoading(false));
  }, []);

  const handlePick = async (userId: number) => {
    try {
      const conversationId = await startConversation(userId);
      onStarted(conversationId);
    } catch (err) {
      setError(getApiErrorMessage(err));
    }
  };

  return (
    <Modal title={t("messagesPage.newConversation")} onClose={onClose}>
      {isLoading ? (
        <div className="flex justify-center py-8">
          <Spinner />
        </div>
      ) : contacts.length === 0 ? (
        <p className="py-6 text-center text-sm text-slate">{t("messagesPage.noContacts")}</p>
      ) : (
        <div className="flex max-h-96 flex-col gap-1 overflow-y-auto">
          {contacts.map((c) => (
            <button
              key={c.userId}
              onClick={() => handlePick(c.userId)}
              className="flex items-center gap-3 rounded-xl p-3 text-start hover:bg-ink/5"
            >
              <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-marker/20 font-display font-bold text-ink">
                {c.fullName.charAt(0)}
              </span>
              <span>
                <span className="block font-bold text-ink">{c.fullName}</span>
                <span className="block text-xs text-slate">{t(`roles.${c.role}`, c.role)}</span>
              </span>
            </button>
          ))}
        </div>
      )}
      {error && <p className="mt-3 text-sm text-clay">{error}</p>}
    </Modal>
  );
}

export function MessagesPage() {
  const { t, i18n } = useTranslation();
  const { user } = useAuth();
  const [searchParams, setSearchParams] = useSearchParams();
  const activeId = searchParams.get("c") ? Number(searchParams.get("c")) : null;

  function timeLabel(iso: string | null) {
    if (!iso) return "";
    const locale = i18n.language === "ar" ? "ar-EG" : "en-US";
    return new Date(iso).toLocaleString(locale, { hour: "2-digit", minute: "2-digit", day: "numeric", month: "short" });
  }

  const [conversations, setConversations] = useState<ConversationSummary[]>([]);
  const [isLoadingList, setIsLoadingList] = useState(true);
  const [messages, setMessages] = useState<MessageItem[]>([]);
  const [isLoadingMessages, setIsLoadingMessages] = useState(false);
  const [draft, setDraft] = useState("");
  const [isSending, setIsSending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [showNewConversation, setShowNewConversation] = useState(false);
  const scrollRef = useRef<HTMLDivElement>(null);

  const loadConversations = () => {
    fetchMyConversations()
      .then(setConversations)
      .finally(() => setIsLoadingList(false));
  };

  useEffect(loadConversations, []);

  useEffect(() => {
    if (!activeId) {
      setMessages([]);
      return;
    }
    setIsLoadingMessages(true);
    fetchConversationMessages(activeId)
      .then((data) => setMessages([...data].reverse()))
      .then(() => markConversationRead(activeId))
      .then(loadConversations)
      .finally(() => setIsLoadingMessages(false));
  }, [activeId]);

  // استقبال الرسائل الجديدة فوريًا عبر SignalR - بيضيفها للمحادثة المفتوحة، وفي كل الأحوال بيحدّث قائمة المحادثات
  useEffect(() => {
    const unsubscribe = onNewMessage((message) => {
      if (activeId && message.conversationId === activeId) {
        setMessages((prev) => [...prev, message]);
        markConversationRead(activeId).catch(() => {});
      }
      loadConversations();
    });
    return unsubscribe;
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [activeId]);

  useEffect(() => {
    scrollRef.current?.scrollTo({ top: scrollRef.current.scrollHeight, behavior: "smooth" });
  }, [messages]);

  const activeConversation = useMemo(
    () => conversations.find((c) => c.conversationId === activeId) ?? null,
    [conversations, activeId]
  );

  const handleSelect = (conversationId: number) => setSearchParams({ c: String(conversationId) });

  const handleStarted = (conversationId: number) => {
    setShowNewConversation(false);
    loadConversations();
    handleSelect(conversationId);
  };

  const handleSend = async (e: FormEvent) => {
    e.preventDefault();
    if (!activeId || !draft.trim()) return;
    setError(null);
    setIsSending(true);
    try {
      const sent = await sendMessage(activeId, draft.trim());
      setMessages((prev) => [...prev, sent]);
      setDraft("");
      loadConversations();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSending(false);
    }
  };

  return (
    <div>
      <div className="mb-5 flex items-center justify-between">
        <h1 className="font-display text-2xl font-bold text-ink">{t("messagesPage.title")}</h1>
        <Button size="sm" onClick={() => setShowNewConversation(true)}>
          <Plus className="h-4 w-4" />
          {t("messagesPage.newConversation")}
        </Button>
      </div>

      <Card className="grid h-[calc(100vh-220px)] min-h-[420px] grid-cols-1 overflow-hidden md:grid-cols-[280px_1fr]">
        {/* قائمة المحادثات - على الموبايل بتظهر لوحدها وتختفي لما محادثة تتفتح (والعكس)، عشان
            المساحة الرأسية المحدودة للكارت متتقسمش بين اللستة والدردشة في نفس الوقت. من md
            لفوق الاتنين ظاهرين جنب بعض دايمًا زي التصميم الأصلي */}
        <div className={`${activeId ? "hidden md:flex" : "flex"} flex-col border-e border-ink/10`}>
          <div className="flex-1 overflow-y-auto">
            {isLoadingList ? (
              <div className="flex justify-center py-8">
                <Spinner />
              </div>
            ) : conversations.length === 0 ? (
              <p className="p-4 text-center text-sm text-slate">{t("messagesPage.noConversations")}</p>
            ) : (
              conversations.map((c) => (
                <button
                  key={c.conversationId}
                  onClick={() => handleSelect(c.conversationId)}
                  className={`flex w-full items-start gap-3 border-b border-ink/5 p-3 text-start ${
                    c.conversationId === activeId ? "bg-marker/10" : "hover:bg-ink/5"
                  }`}
                >
                  <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-full bg-marker/20 font-display font-bold text-ink">
                    {c.otherUserName.charAt(0)}
                  </span>
                  <span className="min-w-0 flex-1">
                    <span className="flex items-center justify-between">
                      <span className="truncate font-bold text-ink">{c.otherUserName}</span>
                      {c.unreadCount > 0 && (
                        <span className="ms-1 flex h-5 min-w-5 shrink-0 items-center justify-center rounded-full bg-clay px-1 text-[10px] font-bold text-white">
                          {c.unreadCount > 9 ? "9+" : c.unreadCount}
                        </span>
                      )}
                    </span>
                    <span className="block truncate text-xs text-slate">{c.lastMessage ?? t("messagesPage.noMessagesYet")}</span>
                  </span>
                </button>
              ))
            )}
          </div>
        </div>

        {/* شاشة الدردشة */}
        <div className={`${activeId ? "flex" : "hidden md:flex"} min-w-0 flex-col`}>
          {!activeId ? (
            <div className="flex flex-1 flex-col items-center justify-center gap-2 text-slate">
              <MessageCircle className="h-10 w-10" />
              <p>{t("messagesPage.selectConversation")}</p>
            </div>
          ) : (
            <>
              <div className="flex items-center gap-2 border-b border-ink/10 p-4">
                {/* زرار الرجوع للستة المحادثات - ظاهر بس على الموبايل، لأن من md لفوق اللستة
                    ظاهرة أصلًا جنب الدردشة ومحتاجاش رجوع */}
                <button
                  type="button"
                  onClick={() => setSearchParams({})}
                  aria-label={t("messagesPage.title")}
                  className="-ms-1.5 flex h-8 w-8 shrink-0 items-center justify-center rounded-lg text-ink hover:bg-ink/5 md:hidden"
                >
                  <ArrowLeft className="h-5 w-5 rtl:hidden" />
                  <ArrowRight className="hidden h-5 w-5 rtl:block" />
                </button>
                <p className="truncate font-display font-bold text-ink">{activeConversation?.otherUserName ?? "..."}</p>
              </div>

              <div ref={scrollRef} className="flex-1 space-y-3 overflow-y-auto p-4">
                {isLoadingMessages ? (
                  <div className="flex justify-center py-8">
                    <Spinner />
                  </div>
                ) : (
                  messages.map((m) => {
                    const isMine = m.senderId === user?.userId;
                    return (
                      <div key={m.id} className={`flex ${isMine ? "justify-start" : "justify-end"}`}>
                        <div
                          className={`max-w-[75%] rounded-2xl px-4 py-2.5 text-sm ${
                            isMine ? "bg-ink text-paper" : "bg-ink/5 text-ink"
                          }`}
                        >
                          <p className="whitespace-pre-wrap">{m.body}</p>
                          <p className={`mt-1 text-[10px] ${isMine ? "text-paper/60" : "text-slate"}`}>
                            {timeLabel(m.sentAt)}
                          </p>
                        </div>
                      </div>
                    );
                  })
                )}
              </div>

              {error && <p className="px-4 text-sm text-clay">{error}</p>}

              <form onSubmit={handleSend} className="flex items-center gap-2 border-t border-ink/10 p-3">
                <input
                  value={draft}
                  onChange={(e) => setDraft(e.target.value)}
                  placeholder={t("messagesPage.typeMessage")}
                  className="flex-1 rounded-xl border border-ink/15 bg-surface px-4 py-2.5 text-ink placeholder:text-slate/60 focus:border-marker focus:outline-none focus:ring-2 focus:ring-marker/60"
                />
                <Button type="submit" size="md" isLoading={isSending} disabled={!draft.trim()}>
                  <Send className="h-4 w-4" />
                </Button>
              </form>
            </>
          )}
        </div>
      </Card>

      {showNewConversation && (
        <NewConversationModal onClose={() => setShowNewConversation(false)} onStarted={handleStarted} />
      )}
    </div>
  );
}
