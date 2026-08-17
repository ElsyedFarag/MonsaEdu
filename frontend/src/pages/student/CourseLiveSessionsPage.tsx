import { useEffect, useRef, useState } from "react";
import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Radio, Video } from "lucide-react";
import { fetchCourseLiveSessions, joinLiveSession, leaveLiveSession } from "../../lib/api/liveSessions";
import { getApiErrorMessage } from "../../lib/api/client";
import type { CourseLiveSession } from "../../types/liveSession";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";

const statusTone = { Scheduled: "neutral", Live: "success", Ended: "neutral", Cancelled: "danger" } as const;

export function CourseLiveSessionsPage() {
  const { t, i18n } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();
  const [sessions, setSessions] = useState<CourseLiveSession[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [joiningId, setJoiningId] = useState<number | null>(null);

  // بنتابع آخر جلسة انضم لها الطالب (في تاب تاني) عشان نسجّل وقت مغادرته بدقة أكبر
  // لحد ما يرجع تاني للتاب ده - بنعتبرها "مغادرة" ونبلّغ السيرفر (Best effort، مش ضروري 100%)
  const joinedSessionIdRef = useRef<number | null>(null);

  useEffect(() => {
    if (!courseId) return;
    fetchCourseLiveSessions(Number(courseId))
      .then(setSessions)
      .finally(() => setIsLoading(false));
  }, [courseId]);

  useEffect(() => {
    const handleVisibilityChange = () => {
      if (document.visibilityState === "visible" && joinedSessionIdRef.current !== null) {
        const id = joinedSessionIdRef.current;
        joinedSessionIdRef.current = null;
        leaveLiveSession(id).catch(() => {});
      }
    };
    document.addEventListener("visibilitychange", handleVisibilityChange);
    return () => document.removeEventListener("visibilitychange", handleVisibilityChange);
  }, []);

  const handleJoin = async (id: number) => {
    setError(null);
    setJoiningId(id);
    try {
      const { meetingUrl } = await joinLiveSession(id);
      if (meetingUrl) {
        joinedSessionIdRef.current = id;
        window.open(meetingUrl, "_blank", "noopener,noreferrer");
      }
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setJoiningId(null);
    }
  };

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-2xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("liveSessions.title")}</h1>

      {error && <p className="mt-4 text-sm text-clay">{error}</p>}

      {sessions.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <Video className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("liveSessions.empty")}</p>
        </Card>
      ) : (
        <div className="mt-6 space-y-3">
          {sessions.map((s) => (
            <Card key={s.id} className="flex flex-wrap items-center justify-between gap-3 p-5">
              <div>
                <span className="flex items-center gap-2 font-bold text-ink">
                  <Radio className="h-4 w-4 text-clay" />
                  {s.title}
                </span>
                <p className="mt-1 text-sm text-slate">
                  {new Date(s.scheduledAt).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US")}
                </p>
                {s.status === "Ended" && s.recordingUrl && (
                  <a href={s.recordingUrl} target="_blank" rel="noreferrer" className="mt-1 inline-block text-sm font-bold text-ink underline">
                    {t("liveSessions.watchRecording")}
                  </a>
                )}
              </div>
              <div className="flex items-center gap-2">
                <Badge tone={statusTone[s.status]}>{t(`liveSessionStatuses.${s.status}`)}</Badge>
                {s.status === "Live" && (
                  <Button size="sm" isLoading={joiningId === s.id} onClick={() => handleJoin(s.id)}>
                    {t("liveSessions.joinNow")}
                  </Button>
                )}
              </div>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
