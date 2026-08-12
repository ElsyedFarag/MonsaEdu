import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Bell, BellOff, CheckCheck, Settings2 } from "lucide-react";
import {
  fetchMyNotifications,
  fetchNotificationPreferences,
  markAllNotificationsRead,
  markNotificationRead,
  updateNotificationPreferences,
} from "../../lib/api/notifications";
import type { NotificationItem, NotificationPreferences } from "../../types/notification";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";

const PAGE_SIZE = 20;

function PreferenceToggle({ label, checked, onChange }: { label: string; checked: boolean; onChange: (value: boolean) => void }) {
  return (
    <label className="flex cursor-pointer items-center justify-between gap-4 py-2">
      <span className="text-sm font-bold text-ink">{label}</span>
      <input
        type="checkbox"
        checked={checked}
        onChange={(e) => onChange(e.target.checked)}
        className="h-5 w-5 shrink-0 cursor-pointer rounded border-ink/20 accent-marker"
      />
    </label>
  );
}

function NotificationPreferencesCard() {
  const { t } = useTranslation();
  const [preferences, setPreferences] = useState<NotificationPreferences | null>(null);
  const [isSaving, setIsSaving] = useState(false);
  const [savedMessageVisible, setSavedMessageVisible] = useState(false);

  useEffect(() => {
    fetchNotificationPreferences().then(setPreferences);
  }, []);

  const handleChange = async (patch: Partial<NotificationPreferences>) => {
    if (!preferences) return;
    const updated = { ...preferences, ...patch };
    setPreferences(updated);
    setIsSaving(true);
    setSavedMessageVisible(false);
    try {
      await updateNotificationPreferences(updated);
      setSavedMessageVisible(true);
      setTimeout(() => setSavedMessageVisible(false), 2500);
    } finally {
      setIsSaving(false);
    }
  };

  if (!preferences) return null;

  return (
    <Card className="mb-6 p-5">
      <div className="mb-1 flex items-center gap-2">
        <Settings2 className="h-4 w-4 text-slate" />
        <h2 className="font-bold text-ink">{t("notifications.preferencesTitle")}</h2>
        {isSaving && <Spinner className="h-3.5 w-3.5" />}
        {savedMessageVisible && <span className="text-xs font-bold text-emerald-600">{t("notifications.preferencesSaved")}</span>}
      </div>
      <p className="mb-2 text-sm text-slate">{t("notifications.preferencesSubtitle")}</p>
      <div className="divide-y divide-ink/10">
        <PreferenceToggle
          label={t("notifications.channelEmail")}
          checked={preferences.emailEnabled}
          onChange={(value) => handleChange({ emailEnabled: value })}
        />
        <PreferenceToggle
          label={t("notifications.channelSms")}
          checked={preferences.smsEnabled}
          onChange={(value) => handleChange({ smsEnabled: value })}
        />
        <PreferenceToggle
          label={t("notifications.channelWhatsApp")}
          checked={preferences.whatsAppEnabled}
          onChange={(value) => handleChange({ whatsAppEnabled: value })}
        />
        <PreferenceToggle
          label={t("notifications.channelPush")}
          checked={preferences.pushEnabled}
          onChange={(value) => handleChange({ pushEnabled: value })}
        />
      </div>
    </Card>
  );
}

export function NotificationsPage() {
  const { t, i18n } = useTranslation();
  const [notifications, setNotifications] = useState<NotificationItem[]>([]);
  const [page, setPage] = useState(1);
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingMore, setIsLoadingMore] = useState(false);
  const [hasMore, setHasMore] = useState(true);
  const [isMarkingAll, setIsMarkingAll] = useState(false);

  const loadFirstPage = () => {
    setIsLoading(true);
    fetchMyNotifications(1, PAGE_SIZE)
      .then((data) => {
        setNotifications(data);
        setPage(1);
        setHasMore(data.length === PAGE_SIZE);
      })
      .finally(() => setIsLoading(false));
  };

  useEffect(loadFirstPage, []);

  const handleLoadMore = async () => {
    setIsLoadingMore(true);
    try {
      const nextPage = page + 1;
      const data = await fetchMyNotifications(nextPage, PAGE_SIZE);
      setNotifications((prev) => [...prev, ...data]);
      setPage(nextPage);
      setHasMore(data.length === PAGE_SIZE);
    } finally {
      setIsLoadingMore(false);
    }
  };

  const handleMarkRead = async (id: number) => {
    setNotifications((prev) => prev.map((n) => (n.id === id ? { ...n, isRead: true } : n)));
    await markNotificationRead(id);
  };

  const handleMarkAllRead = async () => {
    setIsMarkingAll(true);
    try {
      await markAllNotificationsRead();
      setNotifications((prev) => prev.map((n) => ({ ...n, isRead: true })));
    } finally {
      setIsMarkingAll(false);
    }
  };

  const hasUnread = notifications.some((n) => !n.isRead);

  return (
    <div className="mx-auto max-w-2xl">
      <div className="mb-6 flex items-center justify-between">
        <h1 className="font-display text-2xl font-extrabold text-ink">{t("notifications.title")}</h1>
        {hasUnread && (
          <Button size="sm" variant="ghost" isLoading={isMarkingAll} onClick={handleMarkAllRead}>
            <CheckCheck className="h-4 w-4" />
            {t("notifications.markAllRead")}
          </Button>
        )}
      </div>

      <NotificationPreferencesCard />

      {isLoading ? (
        <div className="flex justify-center py-20">
          <Spinner className="h-8 w-8" />
        </div>
      ) : notifications.length === 0 ? (
        <Card className="p-10 text-center">
          <BellOff className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("notifications.empty")}</p>
        </Card>
      ) : (
        <>
          <div className="space-y-2">
            {notifications.map((n) => (
              <Card
                key={n.id}
                className={`flex items-start gap-3 p-4 ${n.isRead ? "" : "border-marker/50 bg-marker/5"}`}
              >
                <span className={`mt-0.5 flex h-8 w-8 shrink-0 items-center justify-center rounded-full ${n.isRead ? "bg-ink/5 text-slate" : "bg-marker/20 text-marker-dark"}`}>
                  <Bell className="h-4 w-4" />
                </span>
                <div className="min-w-0 flex-1">
                  <p className={`text-ink ${n.isRead ? "" : "font-bold"}`}>{n.title}</p>
                  {n.body && <p className="mt-1 text-sm text-slate">{n.body}</p>}
                  <p className="mt-1.5 text-xs text-slate">
                    {new Date(n.createdAt).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US", {
                      year: "numeric",
                      month: "long",
                      day: "numeric",
                      hour: "2-digit",
                      minute: "2-digit",
                    })}
                  </p>
                </div>
                {!n.isRead && (
                  <button
                    onClick={() => handleMarkRead(n.id)}
                    className="shrink-0 whitespace-nowrap rounded-lg px-2.5 py-1 text-xs font-bold text-ink/70 hover:bg-ink/10 hover:text-ink"
                  >
                    {t("notifications.markRead")}
                  </button>
                )}
              </Card>
            ))}
          </div>

          {hasMore && (
            <div className="mt-6 flex justify-center">
              <Button variant="ghost" size="sm" isLoading={isLoadingMore} onClick={handleLoadMore}>
                {t("notifications.loadMore")}
              </Button>
            </div>
          )}
        </>
      )}
    </div>
  );
}
