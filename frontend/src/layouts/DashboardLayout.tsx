import { useState } from "react";
import { Outlet } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Menu } from "lucide-react";
import { Navbar } from "../components/Navbar";
import { Sidebar } from "../components/Sidebar";
import { VerificationBanner } from "../components/VerificationBanner";
import { Seo } from "../components/Seo";

export function DashboardLayout() {
  const { t } = useTranslation();
  // حالة الـ drawer الخاص بلوحة التنقل الجانبية على الموبايل (تحت md) - على الديسكتوب
  // اللوحة الجانبية ظاهرة دايمًا وده معندوش أي تأثير عليها
  const [sidebarOpen, setSidebarOpen] = useState(false);

  return (
    <div className="flex min-h-screen flex-col">
      {/* noIndex عام لكل الداشبورد: صفحات محمية بتسجيل الدخول (بيانات شخصية، امتحانات،
          مدفوعات..) ملهاش أي داعي تتفهرس في جوجل أصلًا - محرك بحث مش هيقدر يفتحها بدون تسجيل
          دخول على أي حال، لكن ده منع صريح بدل الاعتماد بس على حائط تسجيل الدخول. */}
      <Seo title={t("dashboard.title", { defaultValue: "لوحة التحكم" })} noIndex />
      <Navbar />
      <div className="flex flex-1 flex-col md:flex-row">
        {/* شريط بيظهر بس تحت md لفتح لوحة التنقل - على md لفوق اللوحة الجانبية ظاهرة أصلًا
            جنب المحتوى فمفيش داعي له */}
        <div className="flex items-center border-b border-ink/10 bg-surface px-4 py-2.5 md:hidden">
          <button
            type="button"
            onClick={() => setSidebarOpen(true)}
            aria-label={t("nav.openMenu")}
            className="flex items-center gap-2 rounded-lg px-2 py-1.5 text-sm font-bold text-ink hover:bg-ink/5"
          >
            <Menu className="h-5 w-5" />
            {t("sidebar.dashboard")}
          </button>
        </div>
        <Sidebar mobileOpen={sidebarOpen} onClose={() => setSidebarOpen(false)} />
        <main className="min-w-0 flex-1 bg-paper-dim/40 p-4 sm:p-6">
          <VerificationBanner />
          <Outlet />
        </main>
      </div>
    </div>
  );
}
