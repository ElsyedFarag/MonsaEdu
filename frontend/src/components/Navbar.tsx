import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ChevronDown, GraduationCap, LogOut, ShieldOff, User } from "lucide-react";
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
  const isScrolled = useScrolled();

  const handleLogout = () => {
    setMenuOpen(false);
    logout();
    navigate("/");
  };

  const handleLogoutAll = async () => {
    setMenuOpen(false);
    await logoutAllDevices();
    navigate("/");
  };

  return (
    <header
      className={`sticky top-0 z-30 border-b border-ink/10 bg-paper/95 backdrop-blur-sm transition-shadow duration-300 [will-change:backdrop-filter] [transform:translateZ(0)] ${
        isScrolled ? "shadow-sm shadow-ink/5" : ""
      }`}
    >
      <nav
        className={`mx-auto flex max-w-6xl items-center justify-between gap-4 px-6 ${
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

        <div className="flex items-center gap-3">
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
      </nav>

      <div className="border-t border-ink/5 px-6 py-3 md:hidden">
        <GlobalSearch />
      </div>
    </header>
  );
}
