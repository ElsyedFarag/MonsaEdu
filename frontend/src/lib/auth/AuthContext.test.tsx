import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { AuthProvider } from "./AuthContext";
import { useAuth } from "./useAuth";

// بنعمل mock كامل لـ ../api/client عشان اختبارات AuthContext تركّز على منطق الـ Context نفسه
// بس (إدارة الحالة، التخزين المحلي، تسلسل الأحداث) من غير ما تعتمد فعليًا على axios أو أي شبكة -
// نفس المبدأ المستخدم في client.test.ts لكن من منظور "المستهلك" (Consumer) للموديول ده
vi.mock("../api/client", () => ({
  apiClient: { get: vi.fn(), post: vi.fn() },
  silentRefresh: vi.fn(),
  tokenStorage: { setAccessToken: vi.fn(), getAccessToken: vi.fn(), clear: vi.fn() },
}));

// component بسيط بيعرض حالة useAuth ويوفر أزرار لاختبار الأفعال المختلفة - بدل ما نستخدم
// renderHook منفصل عن أي DOM حقيقي (اختيار عملي: أغلب استهلاك AuthContext الفعلي في المشروع
// عن طريق أزرار/فورمات، فده أقرب لسيناريو الاستخدام الحقيقي)
function AuthProbe() {
  const auth = useAuth();
  return (
    <div>
      <span data-testid="loading">{String(auth.isLoading)}</span>
      <span data-testid="authenticated">{String(auth.isAuthenticated)}</span>
      <span data-testid="username">{auth.user?.fullName ?? ""}</span>
      <button
        onClick={() =>
          auth.login({ identifier: "test@example.com", password: "Passw0rd!" }).catch(() => {})
        }
      >
        دخول
      </button>
      <button onClick={() => auth.logout()}>خروج</button>
    </div>
  );
}

async function renderWithAuth() {
  const utils = render(
    <AuthProvider>
      <AuthProbe />
    </AuthProvider>
  );
  // أول حاجة بتحصل عند التحميل هي محاولة استرجاع الجلسة (silentRefresh) - بننتظرها تخلص
  // قبل ما أي اختبار يكمل، وإلا isLoading هيفضل true وممكن نتايج الاختبارات تبقى flaky
  await waitFor(() => expect(screen.getByTestId("loading")).toHaveTextContent("false"));
  return utils;
}

describe("AuthProvider", () => {
  beforeEach(() => {
    localStorage.clear();
    vi.clearAllMocks();
  });

  afterEach(() => {
    localStorage.clear();
  });

  it("لو مفيش جلسة صالحة (silentRefresh بترجّع null)، المستخدم يفضل غير مسجل دخول", async () => {
    const { silentRefresh } = await import("../api/client");
    vi.mocked(silentRefresh).mockResolvedValueOnce(null);

    await renderWithAuth();

    expect(screen.getByTestId("authenticated")).toHaveTextContent("false");
  });

  it("لو فيه جلسة صالحة وبيانات مستخدم متخزنة محليًا، بيسترجعها من غير ما ينادي /auth/me", async () => {
    const { silentRefresh, apiClient } = await import("../api/client");
    vi.mocked(silentRefresh).mockResolvedValueOnce("valid-token");
    localStorage.setItem(
      "monsaedu_user",
      JSON.stringify({ userId: 7, fullName: "سارة أحمد", roles: ["Student"] })
    );

    await renderWithAuth();

    expect(screen.getByTestId("authenticated")).toHaveTextContent("true");
    expect(screen.getByTestId("username")).toHaveTextContent("سارة أحمد");
    expect(apiClient.get).not.toHaveBeenCalled();
  });

  it("لو فيه جلسة صالحة بس من غير بيانات محفوظة، بيجيبها من /auth/me", async () => {
    const { silentRefresh, apiClient } = await import("../api/client");
    vi.mocked(silentRefresh).mockResolvedValueOnce("valid-token");
    vi.mocked(apiClient.get).mockResolvedValueOnce({
      data: { userId: 9, fullName: "محمد علي", roles: ["Teacher"] },
    });

    await renderWithAuth();

    expect(apiClient.get).toHaveBeenCalledWith("/auth/me");
    expect(screen.getByTestId("username")).toHaveTextContent("محمد علي");
    // لازم يتخزن محليًا كمان عشان المرة الجاية متحتاجش تنادي /auth/me تاني
    expect(JSON.parse(localStorage.getItem("monsaedu_user")!).fullName).toBe("محمد علي");
  });

  it("login بتخزن التوكن وبيانات المستخدم لما تنجح مباشرةً (من غير 2FA)", async () => {
    const { silentRefresh, apiClient, tokenStorage } = await import("../api/client");
    vi.mocked(silentRefresh).mockResolvedValueOnce(null);
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: {
        userId: 3,
        fullName: "ياسمين خالد",
        accessToken: "fresh-token",
        roles: ["Student"],
        requiresTwoFactor: false,
      },
    });

    const user = userEvent.setup();
    await renderWithAuth();

    await user.click(screen.getByRole("button", { name: "دخول" }));

    await waitFor(() => expect(screen.getByTestId("authenticated")).toHaveTextContent("true"));
    expect(screen.getByTestId("username")).toHaveTextContent("ياسمين خالد");
    expect(tokenStorage.setAccessToken).toHaveBeenCalledWith("fresh-token");
  });

  it("login ماتخزنش أي حاجة لو الحساب محتاج 2FA (requiresTwoFactor: true)", async () => {
    const { silentRefresh, apiClient, tokenStorage } = await import("../api/client");
    vi.mocked(silentRefresh).mockResolvedValueOnce(null);
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: {
        userId: 5,
        fullName: "",
        accessToken: null,
        roles: [],
        requiresTwoFactor: true,
      },
    });

    const user = userEvent.setup();
    await renderWithAuth();

    await user.click(screen.getByRole("button", { name: "دخول" }));

    // المستخدم لازم يفضل غير مسجل دخول لحد ما يكمل خطوة الـ 2FA (راجع verifyTwoFactor)
    await waitFor(() => expect(tokenStorage.setAccessToken).not.toHaveBeenCalled());
    expect(screen.getByTestId("authenticated")).toHaveTextContent("false");
  });

  it("logout بيمسح حالة المستخدم والتخزين المحلي فورًا من غير ما ينتظر رد السيرفر", async () => {
    const { silentRefresh, apiClient, tokenStorage } = await import("../api/client");
    vi.mocked(silentRefresh).mockResolvedValueOnce("valid-token");
    localStorage.setItem(
      "monsaedu_user",
      JSON.stringify({ userId: 1, fullName: "عمر حسن", roles: ["Student"] })
    );
    // best-effort: نداء /auth/logout ممكن ياخد وقت أو يفشل - المستخدم المفروض يتقفل له
    // الحساب محليًا فورًا برضو (راجع الكومنت في AuthContext.tsx نفسه)
    vi.mocked(apiClient.post).mockImplementation(() => new Promise(() => {}));

    const user = userEvent.setup();
    await renderWithAuth();
    expect(screen.getByTestId("authenticated")).toHaveTextContent("true");

    await act(async () => {
      await user.click(screen.getByRole("button", { name: "خروج" }));
    });

    expect(screen.getByTestId("authenticated")).toHaveTextContent("false");
    expect(tokenStorage.clear).toHaveBeenCalled();
    expect(localStorage.getItem("monsaedu_user")).toBeNull();
  });
});
