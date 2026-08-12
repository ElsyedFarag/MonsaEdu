import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Card } from "../../components/ui/Card";
import { Seo } from "../../components/Seo";

interface LegalSection {
  title: string;
  body: string;
}

export function PrivacyPolicyPage() {
  const { t, i18n } = useTranslation();
  const sections = t("legal.privacy.sections", { returnObjects: true }) as LegalSection[];
  const updatedAt = new Date("2026-08-04").toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US", {
    year: "numeric",
    month: "long",
    day: "numeric",
  });

  return (
    <div className="mx-auto max-w-3xl px-6 py-12">
      <Seo title={t("legal.privacy.title")} />
      <h1 className="mb-2 text-center font-display text-3xl font-black text-ink">
        <span className="highlight-mark">{t("legal.privacy.title")}</span>
      </h1>
      <p className="mb-8 text-center text-sm text-slate">{t("legal.lastUpdated", { date: updatedAt })}</p>

      <Card className="space-y-6 p-8">
        <p className="text-ink/80">{t("legal.privacy.intro")}</p>

        {sections.map((section, index) => (
          <div key={index}>
            <h2 className="mb-1 font-display text-lg font-bold text-ink">{section.title}</h2>
            <p className="text-ink/80">{section.body}</p>
          </div>
        ))}

        <p className="rounded-lg bg-ink/5 p-4 text-xs text-slate">{t("legal.disclaimer")}</p>
      </Card>

      <p className="mt-6 text-center text-sm text-slate">
        <Link to="/terms" className="font-bold text-ink underline">
          {t("footer.termsOfService")}
        </Link>
      </p>
    </div>
  );
}
