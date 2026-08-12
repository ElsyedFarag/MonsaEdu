import { Languages } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useLanguage } from "../lib/i18n/useLanguage";

export function LanguageToggle() {
  const { t } = useTranslation();
  const { toggleLanguage } = useLanguage();

  return (
    <button
      type="button"
      onClick={toggleLanguage}
      className="flex h-9 items-center gap-1.5 rounded-lg px-2.5 text-sm font-bold text-ink hover:bg-ink/5"
    >
      <Languages className="h-[18px] w-[18px]" />
      {t("nav.toggleLanguage")}
    </button>
  );
}
