import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { fireEvent } from "@testing-library/react";
import { Navbar } from "./Navbar";
import { AuthProvider } from "../lib/auth/AuthContext";
import { LanguageProvider } from "../lib/i18n/LanguageContext";
import { ThemeProvider } from "../lib/theme/ThemeContext";
import "../lib/i18n/i18n";

vi.mock("../lib/api/client", () => ({
  apiClient: { get: vi.fn(), post: vi.fn() },
  silentRefresh: vi.fn(),
  tokenStorage: { setAccessToken: vi.fn(), getAccessToken: vi.fn(), clear: vi.fn() },
}));
// عناصر جوه Navbar بتنادي endpoints للإشعارات/الرسائل بس لو المستخدم مسجل دخول - هنا المستخدم
// مش مسجل دخول، فمش محتاجين mock ليهم، لكن GlobalSearch بينادي fetchGrades/fetchSubjects
vi.mock("../lib/api/lookups", () => ({
  fetchGrades: vi.fn().mockResolvedValue([]),
  fetchSubjects: vi.fn().mockResolvedValue([]),
}));

async function renderNavbar() {
  const { silentRefresh } = await import("../lib/api/client");
  vi.mocked(silentRefresh).mockResolvedValue(null);

  const utils = render(
    <MemoryRouter initialEntries={["/"]}>
      <LanguageProvider>
        <ThemeProvider>
          <AuthProvider>
            <Navbar />
          </AuthProvider>
        </ThemeProvider>
      </LanguageProvider>
    </MemoryRouter>
  );
  await screen.findByRole("link", { name: /منصة المعلّم/ });
  return utils;
}

describe("Navbar", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    window.scrollY = 0;
  });

  afterEach(() => {
    window.scrollY = 0;
  });

  it("بيعرض شعار البراند وأزرار الدخول/التسجيل للزائر الغير مسجل", async () => {
    await renderNavbar();

    expect(screen.getByRole("link", { name: "تسجيل الدخول" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "إنشاء حساب" })).toBeInTheDocument();
  });

  it("بيقلل الـ padding ويضيف ظل لما المستخدم يعمل سكرول لتحت", async () => {
    await renderNavbar();
    const header = document.querySelector("header")!;

    expect(header.className).not.toContain("shadow-sm");

    window.scrollY = 50;
    fireEvent.scroll(window);

    expect(header.className).toContain("shadow-sm");
  });

  it("قائمة الموبايل بتكون مقفولة افتراضيًا، وبتفتح وتقفل عند الضغط على زرار الهامبرجر", async () => {
    const user = userEvent.setup();
    await renderNavbar();

    // مفيش زرار "إغلاق القائمة" ظاهر - يعني القائمة مقفولة افتراضيًا
    expect(screen.queryByRole("button", { name: "إغلاق القائمة" })).not.toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "فتح القائمة" }));
    expect(screen.getByRole("button", { name: "إغلاق القائمة" })).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "إغلاق القائمة" }));
    expect(screen.queryByRole("button", { name: "إغلاق القائمة" })).not.toBeInTheDocument();
  });

  it("الضغط على رابط جوه قائمة الموبايل بيقفلها تلقائيًا", async () => {
    const user = userEvent.setup();
    await renderNavbar();

    await user.click(screen.getByRole("button", { name: "فتح القائمة" }));
    // بنلاقي رابط "تسجيل الدخول" التاني (اللي جوه لوحة الموبايل، مش نسخة الديسكتوب) عن طريق
    // getAllBy لأن الاتنين ظاهرين في الـ DOM في بيئة الاختبار (jsdom مبيطبقش CSS فعليًا)
    const mobileLoginLink = screen.getAllByRole("link", { name: "تسجيل الدخول" }).at(-1)!;

    await user.click(mobileLoginLink);

    expect(screen.queryByRole("button", { name: "إغلاق القائمة" })).not.toBeInTheDocument();
  });
});
