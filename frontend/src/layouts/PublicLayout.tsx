import { Outlet, Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { GraduationCap } from "lucide-react";
import { Navbar } from "../components/Navbar";
import { FloatingWhatsAppButton } from "../components/FloatingWhatsAppButton";
import { PwaInstallBanner } from "../components/PwaInstallBanner";

export function PublicLayout() {
  const { t } = useTranslation();
  return (
    <div className="flex min-h-screen flex-col">
      <Navbar />
      <main className="flex-1">
        <Outlet />
      </main>
      <FloatingWhatsAppButton />
      <PwaInstallBanner />
      <footer className="border-t border-ink/10 bg-paper-dim/40">
        <div className="mx-auto grid max-w-6xl grid-cols-1 gap-8 px-6 py-12 sm:grid-cols-[1.3fr_1fr_1fr]">
          <div>
            <Link to="/" className="flex items-center gap-2 font-display text-lg font-extrabold text-ink">
              <GraduationCap className="h-6 w-6 text-marker" strokeWidth={2.5} />
              {t("brand")}
            </Link>
            <p className="mt-3 max-w-xs text-sm leading-relaxed text-slate">{t("footer.tagline")}</p>
          </div>

          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate">{t("footer.linksHeading")}</p>
            <ul className="mt-3 space-y-2 text-sm">
              <li>
                <Link to="/" className="font-bold text-ink/70 hover:text-ink">
                  {t("footer.home")}
                </Link>
              </li>
              <li>
                <Link to="/register?tab=teacher" className="font-bold text-ink/70 hover:text-ink">
                  {t("footer.becomeTeacher")}
                </Link>
              </li>
            </ul>
          </div>

          <div>
            <p className="text-xs font-bold uppercase tracking-wide text-slate">{t("footer.legalHeading")}</p>
            <ul className="mt-3 space-y-2 text-sm">
              <li>
                <Link to="/privacy-policy" className="font-bold text-ink/70 hover:text-ink">
                  {t("footer.privacyPolicy")}
                </Link>
              </li>
              <li>
                <Link to="/terms" className="font-bold text-ink/70 hover:text-ink">
                  {t("footer.termsOfService")}
                </Link>
              </li>
            </ul>
          </div>
        </div>
        <div className="border-t border-ink/10 px-6 py-5 text-center text-sm text-slate">
          {t("footer.rights", { year: new Date().getFullYear() })}
        </div>
      </footer>
    </div>
  );
}
