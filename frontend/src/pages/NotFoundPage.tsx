import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Button } from "../components/ui/Button";
import { Seo } from "../components/Seo";

export function NotFoundPage() {
  const { t } = useTranslation();
  return (
    <div className="flex min-h-screen flex-col items-center justify-center gap-4 px-6 text-center">
      <Seo title={t("notFound.message")} noIndex />
      <h1 className="font-display text-6xl font-black text-ink">404</h1>
      <p className="text-lg text-slate">{t("notFound.message")}</p>
      <Link to="/">
        <Button>{t("notFound.backHome")}</Button>
      </Link>
    </div>
  );
}
