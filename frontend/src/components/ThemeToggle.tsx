import { Moon, Sun } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useTheme } from "../lib/theme/useTheme";

export function ThemeToggle() {
  const { t } = useTranslation();
  const { theme, toggleTheme } = useTheme();
  const isDark = theme === "dark";

  return (
    <button
      type="button"
      onClick={toggleTheme}
      aria-label={isDark ? t("nav.toggleLight") : t("nav.toggleDark")}
      title={isDark ? t("nav.toggleLight") : t("nav.toggleDark")}
      className="flex h-9 w-9 items-center justify-center rounded-lg text-ink hover:bg-ink/5"
    >
      {isDark ? <Sun className="h-[18px] w-[18px]" /> : <Moon className="h-[18px] w-[18px]" />}
    </button>
  );
}
