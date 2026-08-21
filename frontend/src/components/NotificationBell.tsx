import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Bell } from "lucide-react";
import { fetchMyNotifications, fetchUnreadCount, markAllNotificationsRead, markNotificationRead } from "../lib/api/notifications";
import type { NotificationItem } from "../types/notification";

export function NotificationBell() {
  const { t } = useTranslation();
  const [isOpen, setIsOpen] = useState(false);
  const [notifications, setNotifications] = useState<NotificationItem[]>([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const containerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    fetchUnreadCount().then(setUnreadCount).catch(() => {});
    const interval = setInterval(() => {
      fetchUnreadCount().then(setUnreadCount).catch(() => {});
    }, 30000);
    return () => clearInterval(interval);
  }, []);

  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) setIsOpen(false);
    };
    document.addEventListener("mousedown", handleClickOutside);
    return () => document.removeEventListener("mousedown", handleClickOutside);
  }, []);

  const handleToggle = async () => {
    const nextOpen = !isOpen;
    setIsOpen(nextOpen);
    if (nextOpen) {
      const data = await fetchMyNotifications(1, 5);
      setNotifications(data);
    }
  };

  const handleMarkRead = async (id: number) => {
    await markNotificationRead(id);
    setNotifications((prev) => prev.map((n) => (n.id === id ? { ...n, isRead: true } : n)));
    setUnreadCount((prev) => Math.max(0, prev - 1));
  };

  const handleMarkAllRead = async () => {
    await markAllNotificationsRead();
    setNotifications((prev) => prev.map((n) => ({ ...n, isRead: true })));
    setUnreadCount(0);
  };

  return (
    <div className="relative" ref={containerRef}>
      <button
        onClick={handleToggle}
        className="relative rounded-lg p-2 text-ink hover:bg-ink/5"
        aria-label={t("notifications.title")}
      >
        <Bell className="h-5 w-5" />
        {unreadCount > 0 && (
          <span className="absolute -top-0.5 -end-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-clay px-1 text-[10px] font-bold text-white">
            {unreadCount > 9 ? "9+" : unreadCount}
          </span>
        )}
      </button>

      {isOpen && (
        <div className="fixed inset-x-4 top-20 z-40 max-h-[75vh] overflow-y-auto rounded-xl border border-ink/10 bg-surface p-2 shadow-lg md:absolute md:inset-x-auto md:top-auto md:end-0 md:mt-2 md:max-h-none md:w-80 md:max-w-[90vw]">
          <div className="flex items-center justify-between px-2 py-1.5">
            <span className="text-sm font-bold text-ink">{t("notifications.title")}</span>
            {unreadCount > 0 && (
              <button onClick={handleMarkAllRead} className="text-xs font-bold text-marker-dark hover:underline">
                {t("notifications.markAllRead")}
              </button>
            )}
          </div>
          <div className="max-h-80 overflow-y-auto">
            {notifications.length === 0 ? (
              <p className="px-2 py-6 text-center text-sm text-slate">{t("notifications.empty")}</p>
            ) : (
              notifications.map((n) => (
                <button
                  key={n.id}
                  onClick={() => !n.isRead && handleMarkRead(n.id)}
                  className={`block w-full rounded-lg p-2.5 text-start text-sm ${n.isRead ? "text-slate" : "bg-marker/5 font-bold text-ink"}`}
                >
                  <p>{n.title}</p>
                  {n.body && <p className="mt-0.5 text-xs text-slate">{n.body}</p>}
                </button>
              ))
            )}
          </div>
          <Link
            to="/dashboard/notifications"
            onClick={() => setIsOpen(false)}
            className="mt-1 block rounded-lg px-2 py-2 text-center text-sm font-bold text-ink hover:bg-ink/5"
          >
            {t("notifications.viewAll")}
          </Link>
        </div>
      )}
    </div>
  );
}
