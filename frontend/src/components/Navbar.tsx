import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ChevronDown, GraduationCap, LogOut, Menu, ShieldOff, User, X } from "lucide-react";
import { useAuth } from "../lib/auth/useAuth";
import { useScrolled } from "../lib/hooks/useScrolled";
import { Button } from "./ui/Button";
import { NotificationBell } from "./NotificationBell";
import { MessagesBell } from "./MessagesBell";
import { ThemeToggle } from "./ThemeToggle";
import { LanguageToggle } from "./LanguageToggle";
import { GlobalSearch } from "./GlobalSearch";

export function Navbar() {
  const { t } = useTranslation();
  const { isAuthenticated, user, logout, logoutAllDevices } = useAuth();
  const navigate = useNavigate();
  const [menuOpen, setMenuOpen] = useState(false);
  // قائمة الموبايل المنسدلة (هامبرجر) - منفصلة عن menuOpen (قايمة تسجيل الخروج) عمدًا، كل
  // واحدة مستقلة عن التانية وبتتقفل لوحدها
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const isScrolled = useScrolled();

  const handleLogout = () => {
    setMenuOpen(false);
    setMobileMenuOpen(false);
    logout();
    navigate("/");
  };

  const handleLogoutAll = async () => {
    setMenuOpen(false);
    setMobileMenuOpen(false);
    await logoutAllDevices();
    navigate("/");
  };

  return (
    <header
      className={`sticky top-0 z-30 border-b border-ink/10 bg-paper/95 backdrop-blur-sm transition-shadow duration-300 [transform:translateZ(0)] [will-change:backdrop-filter] ${
        isScrolled ? "shadow-sm shadow-ink/5" : ""
      }`}
    >
      {/* ملحوظة أداء: [transform:translateZ(0)] + [will-change:backdrop-filter] بيرفعوا الطبقة دي
          على الـ GPU بدل ما المتصفح يعيد حساب الـ blur من الصفر كل فريم أثناء السكرول - عنصر
          sticky فيه backdrop-blur من غير التلميحين دول بيسبب تقطّع واضح وقت التمرير (خصوصًا على
          الموبايل)، لأن المتصفح مضطر يعيد رسم كل حاجة تحت الشريط في كل مرة تتحرك فيها الصفحة. */}
      <nav
        className={`mx-auto flex max-w-6xl items-center justify-between gap-4 px-6 transition-[padding] duration-300 ${
          isScrolled ? "py-2.5" : "py-4"
        }`}
      >
        <Link to="/" className="flex shrink-0 items-center gap-2 font-display text-xl font-extrabold text-ink">
          <GraduationCap className="h-7 w-7 text-marker" strokeWidth={2.5} />
          {t("brand")}
        </Link>

        <div className="hidden flex-1 justify-center md:flex">
          <GlobalSearch />
        </div>

        {/* عناصر التحكم الكاملة - ظاهرة بس من md لفوق. تحتها بالظبط زرار الهامبرجر البديل
            للموبايل، عشان مانكررش نفس المنطق مرتين */}
        <div className="hidden items-center gap-3 md:flex">
          <LanguageToggle />
          <ThemeToggle />
          {isAuthenticated ? (
            <>
              <MessagesBell />
              <NotificationBell />
              <Link
                to="/dashboard"
                className="flex items-center gap-1.5 rounded-lg px-3 py-2 text-sm font-bold text-ink hover:bg-ink/5"
              >
                <User className="h-4 w-4" />
                {user?.fullName}
              </Link>

              <div className="relative">
                <Button variant="ghost" size="sm" onClick={() => setMenuOpen((v) => !v)}>
                  <LogOut className="h-4 w-4" />
                  {t("nav.logout")}
                  <ChevronDown className="h-3.5 w-3.5" />
                </Button>

                {menuOpen && (
                  <>
                    <div className="fixed inset-0 z-10" onClick={() => setMenuOpen(false)} />
                    <div className="absolute end-0 z-20 mt-2 w-56 rounded-xl border border-ink/10 bg-surface py-1.5 shadow-lg">
                      <button
                        onClick={handleLogout}
                        className="flex w-full items-center gap-2 px-4 py-2.5 text-sm font-bold text-ink hover:bg-ink/5"
                      >
                        <LogOut className="h-4 w-4" />
                        {t("nav.logoutThisDevice")}
                      </button>
                      <button
                        onClick={handleLogoutAll}
                        className="flex w-full items-center gap-2 px-4 py-2.5 text-sm font-bold text-clay hover:bg-clay/5"
                      >
                        <ShieldOff className="h-4 w-4" />
                        {t("nav.logoutAllDevices")}
                      </button>
                    </div>
                  </>
                )}
              </div>
            </>
          ) : (
            <>
              <Link to="/login">
                <Button variant="ghost" size="sm">
                  {t("nav.login")}
                </Button>
              </Link>
              <Link to="/register">
                <Button variant="primary" size="sm">
                  {t("nav.register")}
                </Button>
              </Link>
            </>
          )}
        </div>

        {/* زرار الهامبرجر - ظاهر بس تحت md. بيفتح/يقفل اللوحة المنسدلة تحت من غير ما يعمل أي
            navigation، عشان كده مش Link ولا button داخل form */}
        <button
          type="button"
          onClick={() => setMobileMenuOpen((v) => !v)}
          aria-label={mobileMenuOpen ? t("nav.closeMenu") : t("nav.openMenu")}
          aria-expanded={mobileMenuOpen}
          className="flex h-9 w-9 items-center justify-center rounded-lg text-ink hover:bg-ink/5 md:hidden"
        >
          {mobileMenuOpen ? <X className="h-5 w-5" /> : <Menu className="h-5 w-5" />}
        </button>
      </nav>

      <div className="border-t border-ink/5 px-6 py-3 md:hidden">
        <GlobalSearch />
      </div>

      {/* اللوحة المنسدلة على الموبايل - نفس عناصر التحكم اللي في نسخة الديسكتوب بالظبط، بس
          مرصوصة عمودي بدل صف أفقي واحد كان بيفيض بره الشاشة على أي عرض أصغر من md (المشكلة
          الأصلية: لوجو + مبدّل لغة + مبدّل ثيم + جرس رسائل + جرس إشعارات + اسم المستخدم + زرار
          خروج، كل ده في صف واحد مالوش أي نقطة كسر - على شاشة 375px كان يفيض ويعمل سكرول أفقي
          أو يتقطّع بصريًا) */}
      {mobileMenuOpen && (
        <div className="border-t border-ink/10 px-6 py-4 md:hidden">
          <div className="flex items-center justify-between">
            <LanguageToggle />
            <ThemeToggle />
          </div>

          {isAuthenticated ? (
            <div className="mt-3 flex flex-col gap-1 border-t border-ink/10 pt-3">
              <Link
                to="/dashboard"
                onClick={() => setMobileMenuOpen(false)}
                className="flex items-center gap-2 rounded-lg px-2 py-2.5 text-sm font-bold text-ink hover:bg-ink/5"
              >
                <User className="h-4 w-4 shrink-0" />
                <span className="truncate">{user?.fullName}</span>
              </Link>
              <div className="flex items-center gap-2 px-2 py-1">
                <MessagesBell />
                <NotificationBell />
              </div>
              <button
                onClick={handleLogout}
                className="flex items-center gap-2 rounded-lg px-2 py-2.5 text-start text-sm font-bold text-ink hover:bg-ink/5"
              >
                <LogOut className="h-4 w-4" />
                {t("nav.logoutThisDevice")}
              </button>
              <button
                onClick={handleLogoutAll}
                className="flex items-center gap-2 rounded-lg px-2 py-2.5 text-start text-sm font-bold text-clay hover:bg-clay/5"
              >
                <ShieldOff className="h-4 w-4" />
                {t("nav.logoutAllDevices")}
              </button>
            </div>
          ) : (
            <div className="mt-3 flex flex-col gap-2 border-t border-ink/10 pt-3">
              <Link to="/login" onClick={() => setMobileMenuOpen(false)}>
                <Button variant="ghost" size="sm" className="w-full justify-center">
                  {t("nav.login")}
                </Button>
              </Link>
              <Link to="/register" onClick={() => setMobileMenuOpen(false)}>
                <Button variant="primary" size="sm" className="w-full justify-center">
                  {t("nav.register")}
                </Button>
              </Link>
            </div>
          )}
        </div>
      )}
    </header>
  );
}
