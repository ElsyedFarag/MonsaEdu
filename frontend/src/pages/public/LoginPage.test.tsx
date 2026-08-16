import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { AuthProvider } from "../../lib/auth/AuthContext";
import { LoginPage } from "./LoginPage";
// side-effect import: بيهيّئ i18next بالترجمات الحقيقية (عربي) عشان useTranslation في الصفحة
// والمكونات الفرعية تشتغل عادي - مش بنعمل mock للترجمة نفسها لأن التأكد من ظهور النص الصح
// (زي "دخول"، "كود التحقق") جزء من قيمة الاختبار
import "../../lib/i18n/i18n";

vi.mock("../../lib/api/client", () => ({
  apiClient: { get: vi.fn(), post: vi.fn() },
  silentRefresh: vi.fn(),
  tokenStorage: { setAccessToken: vi.fn(), getAccessToken: vi.fn(), clear: vi.fn() },
  getApiErrorMessage: vi.fn((err: unknown) => {
    const e = err as { response?: { data?: { error?: string } } };
    return e?.response?.data?.error ?? "حدث خطأ غير متوقع. حاول مرة أخرى.";
  }),
}));

// SocialLoginButtons بترجّع null من غير VITE_GOOGLE_CLIENT_ID/VITE_FACEBOOK_APP_ID (مش متحددين
// في بيئة الاختبار)، فمش محتاجين نعمل mock لها أو لأي نداءات API خاصة بيها (socialLogin/fetchGrades)

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async (importOriginal) => {
  const actual = await importOriginal<typeof import("react-router-dom")>();
  return { ...actual, useNavigate: () => mockNavigate };
});

async function renderLoginPage() {
  const { silentRefresh } = await import("../../lib/api/client");
  vi.mocked(silentRefresh).mockResolvedValue(null);

  const utils = render(
    <MemoryRouter initialEntries={["/login"]}>
      <AuthProvider>
        <LoginPage />
      </AuthProvider>
    </MemoryRouter>
  );
  // بننتظر استرجاع الجلسة الأولي (silentRefresh) يخلص قبل أي تفاعل، نفس مبدأ AuthContext.test.tsx
  await screen.findByRole("button", { name: "دخول" });
  return utils;
}

describe("LoginPage", () => {
  beforeEach(() => {
    localStorage.clear();
    vi.clearAllMocks();
  });

  afterEach(() => {
    localStorage.clear();
  });

  it("بيعرض حقول الدخول الأساسية", async () => {
    await renderLoginPage();

    expect(screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف")).toBeInTheDocument();
    expect(screen.getByLabelText("كلمة المرور")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "دخول" })).toBeInTheDocument();
  });

  it("لو المستخدم بدأ بكتابة رقم، الحقل يتحول لواجهة اختيار رقم التليفون زي صفحة إنشاء الحساب", async () => {
    const user = userEvent.setup();
    await renderLoginPage();

    // بنكتب أول حرف بس الأول عشان نلحق نتحقق من التحول قبل ما نكمل الكتابة - الـ DOM node
    // بيتغيّر فعليًا (مش نفس input) لما الوضع يتبدّل من نص عادي لـ PhoneInput
    const initialInput = screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف");
    await user.type(initialInput, "0");

    // دلوقتي المفروض واجهة PhoneInput ظهرت: كود دولة افتراضي (مصر +20) + خانة رقم محلي
    expect(screen.getByText("+20")).toBeInTheDocument();
    const phoneLocalInput = screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف");
    expect(phoneLocalInput).toHaveAttribute("type", "tel");

    await user.type(phoneLocalInput, "1012345678");
    expect(phoneLocalInput).toHaveValue("1012345678");
  });

  it("لو المستخدم بدأ بكتابة حرف، الحقل يفضل نص عادي من غير أي تحويل (إيميل)", async () => {
    const user = userEvent.setup();
    await renderLoginPage();

    const input = screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف");
    await user.type(input, "student123@example.com");

    expect(input).toHaveValue("student123@example.com");
    expect(input).toHaveAttribute("type", "text");
    expect(input).toHaveAttribute("inputmode", "text");
    // مفيش أي واجهة اختيار كود دولة ظهرت - الحقل فضل نص عادي زي ما هو
    expect(screen.queryByText("+20")).not.toBeInTheDocument();
  });

  it("مسح رقم التليفون بالكامل بيرجّع الحقل لوضع النص العادي تاني", async () => {
    const user = userEvent.setup();
    await renderLoginPage();

    const initialInput = screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف");
    await user.type(initialInput, "0");
    const phoneLocalInput = screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف");
    await user.type(phoneLocalInput, "1");
    expect(screen.getByText("+20")).toBeInTheDocument();

    await user.clear(phoneLocalInput);

    // واجهة اختيار الدولة اختفت، ورجعنا لحقل نص عادي بيقدر ياخد إيميل تاني
    expect(screen.queryByText("+20")).not.toBeInTheDocument();
    const textInputAgain = screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف");
    expect(textInputAgain).toHaveAttribute("type", "text");
  });

  it("عند نجاح الدخول (من غير 2FA)، بيوجّه المستخدم لـ /dashboard", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: {
        userId: 1,
        fullName: "محمود سعيد",
        accessToken: "token-abc",
        roles: ["Student"],
        requiresTwoFactor: false,
      },
    });

    const user = userEvent.setup();
    await renderLoginPage();

    await user.type(screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف"), "mahmoud@example.com");
    await user.type(screen.getByLabelText("كلمة المرور"), "Passw0rd!");
    await user.click(screen.getByRole("button", { name: "دخول" }));

    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith("/dashboard", { replace: true }));
    expect(apiClient.post).toHaveBeenCalledWith("/auth/login", {
      identifier: "mahmoud@example.com",
      password: "Passw0rd!",
    });
  });

  it("عند الدخول برقم تليفون، الـ identifier المُرسل بنفس صيغة +20... المخزّنة وقت التسجيل", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { userId: 2, fullName: "أحمد فتحي", accessToken: "token-xyz", roles: ["Student"], requiresTwoFactor: false },
    });

    const user = userEvent.setup();
    await renderLoginPage();

    const initialInput = screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف");
    await user.type(initialInput, "0");
    const phoneLocalInput = screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف");
    await user.type(phoneLocalInput, "1012345678");
    await user.type(screen.getByLabelText("كلمة المرور"), "Passw0rd!");
    await user.click(screen.getByRole("button", { name: "دخول" }));

    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith("/dashboard", { replace: true }));
    // نفس صيغة الرقم الدولي اللي PhoneInput بيبعتها في صفحة التسجيل بالظبط - لازم تتطابق حرفيًا
    // مع اللي مخزّن في عمود Phone بالباك اند، وإلا مطابقة المساواة هناك هتفشل
    expect(apiClient.post).toHaveBeenCalledWith("/auth/login", {
      identifier: "+201012345678",
      password: "Passw0rd!",
    });
  });

  it("عند فشل الدخول، بيعرض رسالة الخطأ ومايوديش لأي صفحة", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post).mockRejectedValueOnce({
      response: { status: 400, data: { error: "بيانات الدخول غير صحيحة" } },
    });

    const user = userEvent.setup();
    await renderLoginPage();

    await user.type(screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف"), "wrong@example.com");
    await user.type(screen.getByLabelText("كلمة المرور"), "wrong-password");
    await user.click(screen.getByRole("button", { name: "دخول" }));

    expect(await screen.findByText("بيانات الدخول غير صحيحة")).toBeInTheDocument();
    expect(mockNavigate).not.toHaveBeenCalled();
  });

  it("لو الحساب محتاج 2FA، بيعرض خطوة كتابة الكود بدل ما يوجّه المستخدم على طول", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { userId: 42, fullName: "", accessToken: null, roles: [], requiresTwoFactor: true },
    });

    const user = userEvent.setup();
    await renderLoginPage();

    await user.type(screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف"), "twofactor@example.com");
    await user.type(screen.getByLabelText("كلمة المرور"), "Passw0rd!");
    await user.click(screen.getByRole("button", { name: "دخول" }));

    expect(await screen.findByText("التحقق بخطوتين")).toBeInTheDocument();
    expect(screen.getByLabelText("كود التحقق")).toBeInTheDocument();
    expect(mockNavigate).not.toHaveBeenCalled();
  });

  it("بعد كتابة كود الـ 2FA الصح، بيوجّه المستخدم لـ /dashboard", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post)
      .mockResolvedValueOnce({
        data: { userId: 42, fullName: "", accessToken: null, roles: [], requiresTwoFactor: true },
      })
      .mockResolvedValueOnce({
        data: { userId: 42, fullName: "هبة إبراهيم", accessToken: "token-2fa", roles: ["Student"] },
      });

    const user = userEvent.setup();
    await renderLoginPage();

    await user.type(screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف"), "heba@example.com");
    await user.type(screen.getByLabelText("كلمة المرور"), "Passw0rd!");
    await user.click(screen.getByRole("button", { name: "دخول" }));

    const codeInput = await screen.findByLabelText("كود التحقق");
    await user.type(codeInput, "123456");
    await user.click(screen.getByRole("button", { name: "تأكيد والدخول" }));

    await waitFor(() => expect(mockNavigate).toHaveBeenCalledWith("/dashboard", { replace: true }));
    expect(apiClient.post).toHaveBeenNthCalledWith(2, "/auth/verify-2fa", { userId: 42, code: "123456" });
  });

  it("زرار إعادة إرسال الكود بينادي endpoint الصحيح", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post)
      .mockResolvedValueOnce({
        data: { userId: 8, fullName: "", accessToken: null, roles: [], requiresTwoFactor: true },
      })
      .mockResolvedValueOnce({ data: {} });

    const user = userEvent.setup();
    await renderLoginPage();

    await user.type(screen.getByLabelText("البريد الإلكتروني أو رقم الهاتف"), "resend@example.com");
    await user.type(screen.getByLabelText("كلمة المرور"), "Passw0rd!");
    await user.click(screen.getByRole("button", { name: "دخول" }));

    await screen.findByLabelText("كود التحقق");
    await user.click(screen.getByRole("button", { name: "إعادة إرسال الكود" }));

    await waitFor(() =>
      expect(apiClient.post).toHaveBeenNthCalledWith(2, "/auth/resend-2fa", { userId: 8 })
    );
    expect(await screen.findByText("تم إرسال كود جديد على بريدك.")).toBeInTheDocument();
  });
});
