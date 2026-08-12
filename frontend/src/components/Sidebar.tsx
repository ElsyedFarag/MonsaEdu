import { NavLink } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { LayoutDashboard, Users, BookOpen, ShieldCheck, MessageCircle, Star, Award, CalendarCheck, Wallet, Receipt, UserCircle, Bell, Library, Heart, BarChart3, Gift, Trophy, Sparkles } from "lucide-react";
import clsx from "clsx";
import { useAuth } from "../lib/auth/useAuth";
import type { Role } from "../lib/auth/types";

interface NavItem {
  to: string;
  labelKey: string;
  icon: typeof LayoutDashboard;
  roles: Role[];
}

const navItems: NavItem[] = [
  { to: "/dashboard", labelKey: "sidebar.dashboard", icon: LayoutDashboard, roles: ["Student", "Teacher", "Parent"] },
  { to: "/dashboard/my-courses", labelKey: "sidebar.myCourses", icon: BookOpen, roles: ["Student"] },
  { to: "/dashboard/wishlist", labelKey: "sidebar.wishlist", icon: Heart, roles: ["Student"] },
  { to: "/dashboard/certificates", labelKey: "sidebar.certificates", icon: Award, roles: ["Student"] },
  { to: "/dashboard/gamification", labelKey: "sidebar.gamification", icon: Trophy, roles: ["Student"] },
  { to: "/dashboard/attendance", labelKey: "sidebar.attendance", icon: CalendarCheck, roles: ["Student"] },
  { to: "/dashboard/analytics", labelKey: "sidebar.analytics", icon: BarChart3, roles: ["Student"] },
  { to: "/dashboard/study-assistant", labelKey: "sidebar.studyAssistant", icon: Sparkles, roles: ["Student"] },
  { to: "/dashboard/my-payments", labelKey: "sidebar.myPayments", icon: Receipt, roles: ["Student"] },
  { to: "/dashboard/referrals", labelKey: "sidebar.referrals", icon: Gift, roles: ["Student"] },
  { to: "/dashboard/students", labelKey: "sidebar.myStudents", icon: Users, roles: ["Parent"] },
  { to: "/dashboard/courses", labelKey: "sidebar.teacherCourses", icon: BookOpen, roles: ["Teacher"] },
  { to: "/dashboard/reviews", labelKey: "sidebar.reviews", icon: Star, roles: ["Teacher"] },
  { to: "/dashboard/question-bank", labelKey: "sidebar.questionBank", icon: Library, roles: ["Teacher"] },
  { to: "/dashboard/earnings", labelKey: "sidebar.earnings", icon: Wallet, roles: ["Teacher"] },
  { to: "/dashboard/admin", labelKey: "sidebar.adminPanel", icon: ShieldCheck, roles: ["Admin", "SuperAdmin"] },
  {
    to: "/dashboard/messages",
    labelKey: "sidebar.messages",
    icon: MessageCircle,
    roles: ["Student", "Teacher", "Admin", "SuperAdmin"],
  },
  {
    to: "/dashboard/notifications",
    labelKey: "sidebar.notifications",
    icon: Bell,
    roles: ["Student", "Teacher", "Parent", "Admin", "SuperAdmin"],
  },
  {
    to: "/dashboard/profile",
    labelKey: "sidebar.profile",
    icon: UserCircle,
    roles: ["Student", "Teacher", "Parent", "Admin", "SuperAdmin"],
  },
];

export function Sidebar() {
  const { t } = useTranslation();
  const { user } = useAuth();
  if (!user) return null;

  const visibleItems = navItems.filter((item) => item.roles.some((r) => user.roles.includes(r)));

  return (
    <aside className="w-64 shrink-0 border-e border-ink/10 bg-surface">
      <nav className="flex flex-col gap-1 p-4">
        {visibleItems.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            end={item.to === "/dashboard"}
            className={({ isActive }) =>
              clsx(
                "flex items-center gap-3 rounded-xl px-4 py-3 text-sm font-bold transition-colors",
                isActive ? "bg-ink text-paper" : "text-ink hover:bg-ink/5"
              )
            }
          >
            <item.icon className="h-5 w-5" />
            {t(item.labelKey)}
          </NavLink>
        ))}
      </nav>
    </aside>
  );
}
