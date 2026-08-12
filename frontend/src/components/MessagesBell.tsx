import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { MessageCircle } from "lucide-react";
import { fetchUnreadMessagesCount } from "../lib/api/messages";
import { onNewMessage } from "../lib/realtime/chatHub";

export function MessagesBell() {
  const { t } = useTranslation();
  const [unreadCount, setUnreadCount] = useState(0);

  useEffect(() => {
    fetchUnreadMessagesCount().then(setUnreadCount).catch(() => {});
    const interval = setInterval(() => {
      fetchUnreadMessagesCount().then(setUnreadCount).catch(() => {});
    }, 30000);

    // تحديث فوري لما توصل رسالة جديدة عن طريق SignalR (بدل ما ننتظر الـ 30 ثانية)
    const unsubscribe = onNewMessage(() => setUnreadCount((prev) => prev + 1));

    return () => {
      clearInterval(interval);
      unsubscribe();
    };
  }, []);

  return (
    <Link to="/dashboard/messages" className="relative rounded-lg p-2 text-ink hover:bg-ink/5" aria-label={t("sidebar.messages")}>
      <MessageCircle className="h-5 w-5" />
      {unreadCount > 0 && (
        <span className="absolute -top-0.5 -end-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-clay px-1 text-[10px] font-bold text-white">
          {unreadCount > 9 ? "9+" : unreadCount}
        </span>
      )}
    </Link>
  );
}
