import { useTranslation } from "react-i18next";
import { useAuth } from "../../lib/auth/useAuth";
import { Card } from "../../components/ui/Card";
import { StudentDashboard } from "../../components/dashboard/StudentDashboard";
import { TeacherDashboard } from "../../components/dashboard/TeacherDashboard";
import { ParentDashboard } from "../../components/dashboard/ParentDashboard";

export function DashboardHomePage() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const isStudent = user?.roles.includes("Student");
  const isTeacher = user?.roles.includes("Teacher");
  const isParent = user?.roles.includes("Parent");

  return (
    <div className="mx-auto max-w-4xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("dashboardHome.welcome", { name: user?.fullName })}</h1>
      <p className="mt-1 text-slate">
        {t("dashboardHome.registeredAs")}{" "}
        <span className="font-bold text-ink">{user?.roles.map((r) => t(`roles.${r}`, r)).join(t("common.listSeparator"))}</span>
      </p>

      {isStudent ? (
        <StudentDashboard />
      ) : isTeacher ? (
        <TeacherDashboard />
      ) : isParent ? (
        <ParentDashboard />
      ) : (
        <Card className="mt-6 p-8 text-center">
          <p className="font-display text-lg font-bold text-ink">{t("dashboardHome.underConstruction")}</p>
          <p className="mt-2 text-slate">{t("dashboardHome.underConstructionDetails")}</p>
        </Card>
      )}
    </div>
  );
}
