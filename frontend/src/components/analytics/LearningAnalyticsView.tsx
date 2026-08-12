import { useTranslation } from "react-i18next";
import { TrendingUp, TrendingDown, Minus, BookX } from "lucide-react";
import type { LearningAnalytics } from "../../types/analytics";
import { Card } from "../ui/Card";
import { ProgressLineChart } from "../charts/ProgressLineChart";
import { WeaknessBarList } from "../charts/WeaknessBarList";

export function LearningAnalyticsView({ data }: { data: LearningAnalytics }) {
  const { t, i18n } = useTranslation();
  const { summary, progressOverTime, weakSubjects } = data;

  if (summary.totalGradedItems === 0) {
    return (
      <Card className="p-10 text-center">
        <BookX className="mx-auto h-10 w-10 text-slate/50" />
        <p className="mt-4 font-bold text-ink">{t("analytics.noData")}</p>
        <p className="mt-1 text-sm text-slate">{t("analytics.noDataHint")}</p>
      </Card>
    );
  }

  const trend = summary.trendPercent;
  const trendTone = trend === null ? "neutral" : trend > 0 ? "success" : trend < 0 ? "danger" : "neutral";
  const TrendIcon = trend === null || trend === 0 ? Minus : trend > 0 ? TrendingUp : TrendingDown;

  const locale = i18n.language === "ar" ? "ar-EG" : "en-US";

  return (
    <div className="flex flex-col gap-6">
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
        <Card className="p-5">
          <p className="text-xs font-bold text-slate">{t("analytics.overallAverage")}</p>
          <p className="mt-2 font-display text-3xl font-extrabold text-ink">
            {summary.overallAveragePercent ?? "—"}
            {summary.overallAveragePercent !== null && "%"}
          </p>
        </Card>
        <Card className="p-5">
          <p className="text-xs font-bold text-slate">{t("analytics.totalGradedItems")}</p>
          <p className="mt-2 font-display text-3xl font-extrabold text-ink">{summary.totalGradedItems}</p>
        </Card>
        <Card className="p-5">
          <p className="text-xs font-bold text-slate">{t("analytics.trend")}</p>
          <p
            className={
              "mt-2 flex items-center gap-2 font-display text-3xl font-extrabold " +
              (trendTone === "success" ? "text-pine" : trendTone === "danger" ? "text-clay" : "text-ink")
            }
          >
            <TrendIcon className="h-6 w-6" />
            {trend === null ? "—" : `${trend > 0 ? "+" : ""}${trend}%`}
          </p>
        </Card>
      </div>

      <Card className="p-5">
        <h3 className="font-display text-lg font-extrabold text-ink">{t("analytics.progressOverTime")}</h3>
        <div className="mt-4">
          <ProgressLineChart
            points={progressOverTime.map((p) => ({
              label: new Date(p.date).toLocaleDateString(locale, { month: "short", day: "numeric" }),
              value: p.percentScore,
            }))}
          />
        </div>
      </Card>

      <Card className="p-5">
        <h3 className="font-display text-lg font-extrabold text-ink">{t("analytics.weakSubjects")}</h3>
        <p className="mt-1 text-sm text-slate">{t("analytics.weakSubjectsHint")}</p>
        <div className="mt-4">
          <WeaknessBarList
            items={weakSubjects.map((s) => ({
              label: s.subjectName,
              value: s.averagePercent,
              sublabel: t("analytics.itemsCount", { count: s.itemsCount }),
            }))}
          />
        </div>
      </Card>
    </div>
  );
}
