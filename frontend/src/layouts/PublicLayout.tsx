import { Outlet, Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Navbar } from "../components/Navbar";

export function PublicLayout() {
  const { t } = useTranslation();
  return (
    <div className="flex min-h-screen flex-col">
      <Navbar />
      <main className="flex-1">
        <Outlet />
      </main>
      <footer className="border-t border-ink/10 py-8 text-center text-sm text-slate">
        <div className="mb-3 flex items-center justify-center gap-4">
          <Link to="/privacy-policy" className="font-bold text-ink/70 hover:text-ink">
            {t("footer.privacyPolicy")}
          </Link>
          <Link to="/terms" className="font-bold text-ink/70 hover:text-ink">
            {t("footer.termsOfService")}
          </Link>
        </div>
        {t("footer.rights", { year: new Date().getFullYear() })}
      </footer>
    </div>
  );
}
