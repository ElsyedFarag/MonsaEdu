import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Sparkles } from "lucide-react";
import { fetchMyLearningAnalytics } from "../../lib/api/analytics";
import { generateStudyPlan } from "../../lib/api/studyAssistant";
import { getApiErrorMessage } from "../../lib/api/client";
import type { LearningAnalytics } from "../../types/analytics";
import { LearningAnalyticsView } from "../../components/analytics/LearningAnalyticsView";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";

// خطة المذاكرة المقترحة بالذكاء الاصطناعي (بند 3.14 في وثيقة المتطلبات) - بتتحسب وقت الطلب
// بس (زرار)، مبنية على نفس بيانات تحليلات الطالب المعروضة فوقها في نفس الصفحة
function StudyPlanSection() {
  const { t } = useTranslation();
  const [plan, setPlan] = useState<{ overviewAr: string; focusAreasAr: string[]; weeklyActionsAr: string[] } | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const handleGenerate = async () => {
    setError(null);
    setIsLoading(true);
    try {
      const result = await generateStudyPlan();
      if (!result.isAvailable || !result.overviewAr) {
        setError(t("aiFeatures.studyPlanNotAvailable"));
        return;
      }
      setPlan({ overviewAr: result.overviewAr, focusAreasAr: result.focusAreasAr, weeklyActionsAr: result.weeklyActionsAr });
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <Card className="mt-6 p-5">
      <div className="flex items-center justify-between gap-3">
        <h2 className="flex items-center gap-1.5 font-display text-lg font-bold text-ink">
          <Sparkles className="h-5 w-5 text-marker-dark" />
          {t("aiFeatures.studyPlanTitle")}
        </h2>
        <Button size="sm" variant="ghost" isLoading={isLoading} onClick={handleGenerate}>
          {t("aiFeatures.studyPlanButton")}
        </Button>
      </div>

      {error && <p className="mt-3 text-sm text-clay">{error}</p>}

      {plan && (
        <div className="mt-4 space-y-4">
          <p className="text-sm leading-relaxed text-ink/80">{plan.overviewAr}</p>
          {plan.focusAreasAr.length > 0 && (
            <div>
              <p className="text-sm font-bold text-ink">{t("aiFeatures.studyPlanFocusAreas")}</p>
              <ul className="mt-1.5 list-disc space-y-1 ps-5">
                {plan.focusAreasAr.map((item, i) => (
                  <li key={i} className="text-sm text-ink/80">
                    {item}
                  </li>
                ))}
              </ul>
            </div>
          )}
          {plan.weeklyActionsAr.length > 0 && (
            <div>
              <p className="text-sm font-bold text-ink">{t("aiFeatures.studyPlanWeeklyActions")}</p>
              <ul className="mt-1.5 list-disc space-y-1 ps-5">
                {plan.weeklyActionsAr.map((item, i) => (
                  <li key={i} className="text-sm text-ink/80">
                    {item}
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>
      )}
    </Card>
  );
}

export function MyAnalyticsPage() {
  const { t } = useTranslation();
  const [data, setData] = useState<LearningAnalytics | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchMyLearningAnalytics()
      .then(setData)
      .finally(() => setIsLoading(false));
  }, []);

  if (isLoading || !data) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-4xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("myAnalytics.title")}</h1>
      <p className="mt-1 text-slate">{t("myAnalytics.subtitle")}</p>
      <div className="mt-6">
        <LearningAnalyticsView data={data} />
      </div>
      <StudyPlanSection />
    </div>
  );
}
