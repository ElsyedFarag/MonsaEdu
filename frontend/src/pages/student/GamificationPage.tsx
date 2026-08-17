import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import clsx from "clsx";
import { Trophy, Users, Lock } from "lucide-react";
import { fetchLeaderboard, fetchMyGamificationSummary } from "../../lib/api/gamification";
import type { Leaderboard, MyGamificationSummary } from "../../types/gamification";
import { Card } from "../../components/ui/Card";
import { Spinner } from "../../components/ui/Spinner";

export function GamificationPage() {
  const { t, i18n } = useTranslation();
  const [summary, setSummary] = useState<MyGamificationSummary | null>(null);
  const [leaderboard, setLeaderboard] = useState<Leaderboard | null>(null);
  const [scope, setScope] = useState<"grade" | "all">("grade");
  const [isLoading, setIsLoading] = useState(true);
  const [isLeaderboardLoading, setIsLeaderboardLoading] = useState(false);

  function formatDate(iso: string) {
    const locale = i18n.language === "ar" ? "ar-EG" : "en-US";
    return new Date(iso).toLocaleDateString(locale, { year: "numeric", month: "long", day: "numeric" });
  }

  useEffect(() => {
    Promise.all([fetchMyGamificationSummary(), fetchLeaderboard(true)])
      .then(([s, lb]) => {
        setSummary(s);
        setLeaderboard(lb);
      })
      .finally(() => setIsLoading(false));
  }, []);

  useEffect(() => {
    if (isLoading) return;
    setIsLeaderboardLoading(true);
    fetchLeaderboard(scope === "grade")
      .then(setLeaderboard)
      .finally(() => setIsLeaderboardLoading(false));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [scope]);

  if (isLoading || !summary) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("gamification.title")}</h1>

      {/* بطاقة النقاط والترتيب */}
      <Card className="mt-6 flex flex-col gap-4 p-6 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <p className="text-sm text-slate">{t("gamification.totalPoints")}</p>
          <p className="font-display text-4xl font-extrabold text-marker-dark">{summary.totalPoints}</p>
        </div>
        <div className="flex items-center gap-2 rounded-xl bg-pine-light px-4 py-2 text-pine">
          <Trophy className="h-5 w-5" />
          <span className="font-bold">
            {t("gamification.rankInGrade", { rank: summary.rankInGrade, grade: summary.gradeName })}
          </span>
        </div>
      </Card>

      {/* الشارات */}
      <section className="mt-8">
        <h2 className="font-display text-lg font-bold text-ink">{t("gamification.badges")}</h2>

        {summary.earnedBadges.length > 0 && (
          <div className="mt-3 grid grid-cols-2 gap-3 sm:grid-cols-3">
            {summary.earnedBadges.map((b) => (
              <Card key={b.badgeId} className="flex flex-col items-center gap-1 p-4 text-center">
                <span className="text-3xl">{b.iconEmoji}</span>
                <p className="font-bold text-ink">{b.nameAr}</p>
                <p className="text-xs text-slate">{b.descriptionAr}</p>
                <p className="mt-1 text-[11px] text-pine">{formatDate(b.earnedAt)}</p>
              </Card>
            ))}
          </div>
        )}

        {summary.lockedBadges.length > 0 && (
          <div className="mt-4 space-y-2">
            {summary.lockedBadges.map((b) => {
              const progress = Math.min(100, Math.round((b.currentValue / b.threshold) * 100));
              return (
                <Card key={b.badgeId} className="flex items-center gap-3 p-3 opacity-70">
                  <span className="text-2xl grayscale">{b.iconEmoji}</span>
                  <div className="flex-1">
                    <div className="flex items-center gap-1.5">
                      <p className="font-bold text-ink">{b.nameAr}</p>
                      <Lock className="h-3.5 w-3.5 text-slate" />
                    </div>
                    <p className="text-xs text-slate">{b.descriptionAr}</p>
                    <div className="mt-1.5 h-1.5 w-full rounded-full bg-paper-dim">
                      <div className="h-1.5 rounded-full bg-marker" style={{ width: `${progress}%` }} />
                    </div>
                  </div>
                  <span className="text-xs font-bold text-slate">
                    {b.currentValue}/{b.threshold}
                  </span>
                </Card>
              );
            })}
          </div>
        )}
      </section>

      {/* لوحة الصدارة */}
      <section className="mt-8">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2 className="font-display text-lg font-bold text-ink">{t("gamification.leaderboard")}</h2>
          <div className="flex gap-1 rounded-lg bg-paper-dim p-1">
            <button
              onClick={() => setScope("grade")}
              className={clsx(
                "rounded-md px-3 py-1 text-sm font-bold transition",
                scope === "grade" ? "bg-surface text-ink shadow-sm" : "text-slate"
              )}
            >
              {t("gamification.myGrade")}
            </button>
            <button
              onClick={() => setScope("all")}
              className={clsx(
                "rounded-md px-3 py-1 text-sm font-bold transition",
                scope === "all" ? "bg-surface text-ink shadow-sm" : "text-slate"
              )}
            >
              {t("gamification.allGrades")}
            </button>
          </div>
        </div>

        {isLeaderboardLoading || !leaderboard ? (
          <div className="flex justify-center py-10">
            <Spinner className="h-6 w-6" />
          </div>
        ) : leaderboard.topStudents.length === 0 ? (
          <Card className="mt-4 p-10 text-center">
            <Users className="mx-auto h-10 w-10 text-slate/50" />
            <p className="mt-4 font-bold text-ink">{t("gamification.noLeaderboardData")}</p>
          </Card>
        ) : (
          <Card className="mt-4 divide-y divide-ink/10">
            {leaderboard.topStudents.map((entry) => (
              <div
                key={entry.studentId}
                className={clsx(
                  "flex items-center gap-3 p-3",
                  entry.isCurrentUser && "bg-marker/10"
                )}
              >
                <span
                  className={clsx(
                    "flex h-8 w-8 shrink-0 items-center justify-center rounded-full font-display font-bold",
                    entry.rank === 1 && "bg-marker text-ink-solid",
                    entry.rank === 2 && "bg-slate/30 text-ink",
                    entry.rank === 3 && "bg-marker-dark/30 text-ink",
                    entry.rank > 3 && "bg-paper-dim text-slate"
                  )}
                >
                  {entry.rank}
                </span>
                <div className="flex-1">
                  <p className="font-bold text-ink">
                    {entry.studentName}
                    {entry.isCurrentUser && (
                      <span className="ms-2 text-xs font-normal text-marker-dark">
                        ({t("gamification.you")})
                      </span>
                    )}
                  </p>
                  <p className="text-xs text-slate">{t("gamification.badgeCount", { count: entry.badgeCount })}</p>
                </div>
                <span className="font-display font-bold text-marker-dark">{entry.totalPoints}</span>
              </div>
            ))}

            {leaderboard.myEntry && !leaderboard.topStudents.some((s) => s.isCurrentUser) && (
              <div className="flex items-center gap-3 bg-marker/10 p-3">
                <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-paper-dim font-display font-bold text-slate">
                  {leaderboard.myEntry.rank}
                </span>
                <div className="flex-1">
                  <p className="font-bold text-ink">
                    {leaderboard.myEntry.studentName}
                    <span className="ms-2 text-xs font-normal text-marker-dark">({t("gamification.you")})</span>
                  </p>
                </div>
                <span className="font-display font-bold text-marker-dark">{leaderboard.myEntry.totalPoints}</span>
              </div>
            )}
          </Card>
        )}
      </section>
    </div>
  );
}
