import { type FormEvent, useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { Send, Sparkles, User } from "lucide-react";
import { askStudyAssistant, type ChatTurn } from "../../lib/api/studyAssistant";
import { getApiErrorMessage } from "../../lib/api/client";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";

// المساعد الدراسي التفاعلي (Chat) - بند 3.14 في وثيقة المتطلبات. المحادثة "بلا حالة" في
// السيرفر بقصد (راجع الشرح في lib/api/studyAssistant.ts) - بنحتفظ بيها هنا في الذاكرة بس،
// فلو الطالب عمل Refresh للصفحة هتبدأ المحادثة من جديد، وده مقبول لميزة مساعدة بسيطة زي دي
export function StudyAssistantPage() {
  const { t } = useTranslation();
  const [messages, setMessages] = useState<ChatTurn[]>([]);
  const [input, setInput] = useState("");
  const [isSending, setIsSending] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const scrollRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    scrollRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages, isSending]);

  const handleSend = async (e: FormEvent) => {
    e.preventDefault();
    const trimmed = input.trim();
    if (!trimmed || isSending) return;

    setError(null);
    const history = messages;
    const nextMessages: ChatTurn[] = [...messages, { role: "user", content: trimmed }];
    setMessages(nextMessages);
    setInput("");
    setIsSending(true);

    try {
      const result = await askStudyAssistant(history, trimmed);
      if (!result.isAvailable || !result.reply) {
        setError(t("aiFeatures.chatNotAvailable"));
        setMessages(messages); // رجّع الحالة زي ما كانت - الرسالة متبعتتش فعليًا
        return;
      }
      setMessages([...nextMessages, { role: "assistant", content: result.reply }]);
    } catch (err) {
      setError(getApiErrorMessage(err));
      setMessages(messages);
    } finally {
      setIsSending(false);
    }
  };

  return (
    <div className="mx-auto flex h-[calc(100vh-8rem)] max-w-2xl flex-col">
      <div className="mb-4 flex items-center gap-2">
        <Sparkles className="h-6 w-6 text-marker-dark" />
        <h1 className="font-display text-2xl font-extrabold text-ink">{t("aiFeatures.chatTitle")}</h1>
      </div>

      <Card className="flex flex-1 flex-col overflow-hidden p-0">
        <div className="flex-1 overflow-y-auto p-4">
          {messages.length === 0 ? (
            <p className="py-10 text-center text-sm text-slate">{t("aiFeatures.chatEmpty")}</p>
          ) : (
            <div className="flex flex-col gap-3">
              {messages.map((m, i) => (
                <div key={i} className={`flex items-start gap-2 ${m.role === "user" ? "flex-row-reverse" : ""}`}>
                  <div
                    className={`flex h-7 w-7 shrink-0 items-center justify-center rounded-full ${
                      m.role === "user" ? "bg-ink text-paper" : "bg-marker/20 text-marker-dark"
                    }`}
                  >
                    {m.role === "user" ? <User className="h-4 w-4" /> : <Sparkles className="h-4 w-4" />}
                  </div>
                  <div
                    className={`max-w-[80%] whitespace-pre-wrap rounded-2xl px-4 py-2.5 text-sm ${
                      m.role === "user" ? "bg-ink text-paper" : "bg-ink/5 text-ink"
                    }`}
                  >
                    {m.content}
                  </div>
                </div>
              ))}
              {isSending && (
                <div className="flex items-center gap-2">
                  <div className="flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-marker/20 text-marker-dark">
                    <Sparkles className="h-4 w-4" />
                  </div>
                  <Spinner className="h-5 w-5" />
                </div>
              )}
              <div ref={scrollRef} />
            </div>
          )}
        </div>

        {error && <p className="px-4 pb-2 text-sm text-clay">{error}</p>}

        <form onSubmit={handleSend} className="flex items-center gap-2 border-t border-ink/10 p-3">
          <input
            value={input}
            onChange={(e) => setInput(e.target.value)}
            placeholder={t("aiFeatures.chatPlaceholder")}
            className="flex-1 rounded-xl border border-ink/15 bg-surface px-4 py-2.5 text-sm outline-none focus:border-ink/40"
          />
          <Button type="submit" size="sm" isLoading={isSending} disabled={!input.trim()}>
            <Send className="h-4 w-4" />
            {t("aiFeatures.chatSend")}
          </Button>
        </form>
      </Card>
    </div>
  );
}
