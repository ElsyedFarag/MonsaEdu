import { Outlet } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Navbar } from "../components/Navbar";
import { Sidebar } from "../components/Sidebar";
import { VerificationBanner } from "../components/VerificationBanner";
import { Seo } from "../components/Seo";

export function DashboardLayout() {
  const { t } = useTranslation();
  return (
    <div className="flex min-h-screen flex-col">
      {/* noIndex عام لكل الداشبورد: صفحات محمية بتسجيل الدخول (بيانات شخصية، امتحانات،
          مدفوعات..) ملهاش أي داعي تتفهرس في جوجل أصلًا - محرك بحث مش هيقدر يفتحها بدون تسجيل
          دخول على أي حال، لكن ده منع صريح بدل الاعتماد بس على حائط تسجيل الدخول. */}
      <Seo title={t("dashboard.title", { defaultValue: "لوحة التحكم" })} noIndex />
      <Navbar />
      <div className="flex flex-1">
        <Sidebar />
        <main className="flex-1 bg-paper-dim/40 p-6">
          <VerificationBanner />
          <Outlet />
        </main>
      </div>
    </div>
  );
}
