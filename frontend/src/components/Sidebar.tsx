import { NavLink } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { LayoutDashboard, Users, BookOpen, ShieldCheck, MessageCircle, Star, Award, CalendarCheck, Wallet, Receipt, UserCircle, Bell, Library, Heart, BarChart3, Gift, Trophy, Sparkles, X } from "lucide-react";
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

interface SidebarProps {
  /** هل اللوحة الجانبية مفتوحة كـ drawer فوق المحتوى على الموبايل (تحت md) */
  mobileOpen?: boolean;
  /** بيتنفّذ لما المستخدم يقفل الـ drawer (زرار X، الخلفية المعتمة، أو الضغط على لينك) */
  onClose?: () => void;
}

export function Sidebar({ mobileOpen = false, onClose }: SidebarProps) {
  const { t } = useTranslation();
  const { user } = useAuth();
  if (!user) return null;

  const visibleItems = navItems.filter((item) => item.roles.some((r) => user.roles.includes(r)));

  const navLinks = (onLinkClick?: () => void) => (
    <nav className="flex flex-col gap-1 p-4">
      {visibleItems.map((item) => (
        <NavLink
          key={item.to}
          to={item.to}
          end={item.to === "/dashboard"}
          onClick={onLinkClick}
          className={({ isActive }) =>
            clsx(
              "flex items-center gap-3 rounded-xl px-4 py-3 text-sm font-bold transition-colors",
              isActive ? "bg-ink text-paper" : "text-ink hover:bg-ink/5"
            )
          }
        >
          <item.icon className="h-5 w-5 shrink-0" />
          {t(item.labelKey)}
        </NavLink>
      ))}
    </nav>
  );

  return (
    <>
      {/* نسخة الديسكتوب - جزء تابت من التخطيط، ظاهرة بس من md لفوق */}
      <aside className="hidden w-64 shrink-0 border-e border-ink/10 bg-surface md:block">{navLinks()}</aside>

      {/* نسخة الموبايل - drawer منزلق فوق المحتوى، مقفول افتراضيًا. الخلفية المعتمة والـ drawer
          نفسه بيختفوا تمامًا (pointer-events-none) لما يكونوا مقفولين عشان مايمنعوش الضغط على
          المحتوى اللي تحتهم حتى وهما شفافين أثناء الترانزيشن */}
      <div
        className={clsx(
          "fixed inset-0 z-40 bg-ink/40 transition-opacity duration-300 md:hidden",
          mobileOpen ? "opacity-100" : "pointer-events-none opacity-0"
        )}
        onClick={onClose}
        aria-hidden="true"
      />
      <aside
        className={clsx(
          "fixed inset-y-0 start-0 z-50 w-72 max-w-[80vw] overflow-y-auto border-e border-ink/10 bg-surface shadow-xl transition-transform duration-300 md:hidden",
          mobileOpen ? "translate-x-0" : "-translate-x-full rtl:translate-x-full"
        )}
        role="dialog"
        aria-modal="true"
        aria-label={t("sidebar.dashboard")}
      >
        <div className="flex items-center justify-between border-b border-ink/10 p-4">
          <span className="font-display text-sm font-extrabold text-ink">{t("sidebar.dashboard")}</span>
          <button
            type="button"
            onClick={onClose}
            aria-label={t("nav.closeMenu")}
            className="flex h-9 w-9 items-center justify-center rounded-lg text-ink hover:bg-ink/5"
          >
            <X className="h-5 w-5" />
          </button>
        </div>
        {navLinks(onClose)}
      </aside>
    </>
  );
}
