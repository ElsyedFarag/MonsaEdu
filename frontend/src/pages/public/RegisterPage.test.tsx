import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { AuthProvider } from "../../lib/auth/AuthContext";
import { RegisterPage } from "./RegisterPage";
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

vi.mock("../../lib/api/lookups", () => ({
  fetchGrades: vi.fn(),
  fetchGovernorates: vi.fn(),
  fetchCenters: vi.fn(),
}));

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async (importOriginal) => {
  const actual = await importOriginal<typeof import("react-router-dom")>();
  return { ...actual, useNavigate: () => mockNavigate };
});

const GRADES = [{ id: 1, name: "الصف الأول الثانوي" }];
const GOVERNORATES = [{ id: 10, name: "القاهرة" }];
const CENTERS = [{ id: 100, name: "مركز مدينة نصر" }];

async function renderRegisterPage(initialPath = "/register") {
  const { silentRefresh } = await import("../../lib/api/client");
  const { fetchGrades, fetchGovernorates, fetchCenters } = await import("../../lib/api/lookups");
  vi.mocked(silentRefresh).mockResolvedValue(null);
  vi.mocked(fetchGrades).mockResolvedValue(GRADES as never);
  vi.mocked(fetchGovernorates).mockResolvedValue(GOVERNORATES as never);
  vi.mocked(fetchCenters).mockResolvedValue(CENTERS as never);

  const utils = render(
    <MemoryRouter initialEntries={[initialPath]}>
      <AuthProvider>
        <RegisterPage />
      </AuthProvider>
    </MemoryRouter>
  );
  await screen.findByRole("button", { name: "إنشاء الحساب" });
  return utils;
}

// بيملأ الحقول المشتركة بين التبويبات التلاتة (الاسم/الإيميل/كلمة المرور) والموافقة على الشروط،
// عشان كل اختبار submit يركّز بس على الفرق الفعلي بين الحالات (نوع الحساب/حقول إضافية)
async function fillCommonFields(user: ReturnType<typeof userEvent.setup>) {
  await user.type(screen.getByLabelText("الاسم بالكامل"), "خالد إبراهيم");
  await user.type(screen.getByLabelText("البريد الإلكتروني"), "khaled@example.com");
  await user.type(screen.getByLabelText("كلمة المرور"), "Passw0rd!");
  await user.click(screen.getByRole("checkbox"));
}

describe("RegisterPage", () => {
  beforeEach(() => {
    localStorage.clear();
    vi.clearAllMocks();
  });

  afterEach(() => {
    localStorage.clear();
  });

  it("افتراضيًا بيبدأ على تبويب الطالب وبيجيب الصفوف والمحافظات", async () => {
    const { fetchGrades, fetchGovernorates } = await import("../../lib/api/lookups");
    await renderRegisterPage();

    expect(screen.getByLabelText("الصف الدراسي")).toBeInTheDocument();
    expect(screen.getByLabelText("المحافظة")).toBeInTheDocument();
    expect(fetchGrades).toHaveBeenCalledTimes(1);
    expect(fetchGovernorates).toHaveBeenCalledTimes(1);
  });

  it("كود الإحالة بيتعبّى تلقائيًا من ?ref= في الرابط", async () => {
    await renderRegisterPage("/register?ref=FRIEND2026");
    expect(screen.getByLabelText("كود الإحالة (اختياري)")).toHaveValue("FRIEND2026");
  });

  it("التبديل لتبويب المدرس بيخفي حقول الطالب (الصف/المحافظة/المركز) وبيعرض تنويه المراجعة", async () => {
    const user = userEvent.setup();
    await renderRegisterPage();

    await user.click(screen.getByRole("button", { name: "مدرس" }));

    expect(screen.queryByLabelText("الصف الدراسي")).not.toBeInTheDocument();
    expect(screen.queryByLabelText("المحافظة")).not.toBeInTheDocument();
    expect(screen.getByText(/حسابك هيتفعّل بعد ما فريق الإدارة/)).toBeInTheDocument();
  });

  it("اختيار محافظة بيجيب المراكز التابعة ليها، وتغيير المحافظة بيصفّر المركز المختار", async () => {
    const { fetchCenters } = await import("../../lib/api/lookups");
    const user = userEvent.setup();
    await renderRegisterPage();

    await user.selectOptions(screen.getByLabelText("المحافظة"), "10");
    expect(fetchCenters).toHaveBeenCalledWith(10);

    const centerSelect = await screen.findByLabelText("المركز");
    await user.selectOptions(centerSelect, "100");
    expect(centerSelect).toHaveValue("100");

    // تغيير المحافظة تاني (حتى لغير موجودة) لازم يصفّر اختيار المركز القديم عشان مايفضلش
    // مربوط بمركز تابع لمحافظة مختلفة عن غير قصد
    await user.selectOptions(screen.getByLabelText("المحافظة"), "");
    await waitFor(() => expect(screen.getByLabelText("المركز")).toHaveValue(""));
  });

  it("مايبعتش الفورم لو مفيش موافقة على الشروط والأحكام", async () => {
    const { apiClient } = await import("../../lib/api/client");
    const user = userEvent.setup();
    await renderRegisterPage();

    await user.type(screen.getByLabelText("الاسم بالكامل"), "خالد إبراهيم");
    await user.type(screen.getByLabelText("كلمة المرور"), "Passw0rd!");
    await user.selectOptions(screen.getByLabelText("الصف الدراسي"), "1");
    await user.selectOptions(screen.getByLabelText("المحافظة"), "10");
    await user.selectOptions(await screen.findByLabelText("المركز"), "100");
    // عمدًا من غير ما نضغط على checkbox الموافقة

    await user.click(screen.getByRole("button", { name: "إنشاء الحساب" }));

    expect(
      await screen.findByText("لازم توافق على الشروط والأحكام وسياسة الخصوصية عشان تكمل التسجيل.")
    ).toBeInTheDocument();
    expect(apiClient.post).not.toHaveBeenCalled();
  });

  it("تسجيل طالب ناجح: بيبعت كل الحقول المطلوبة ويوجّه لـ /dashboard مع referralApplied", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { userId: 55, accessToken: "student-token", referralApplied: true },
    });

    const user = userEvent.setup();
    await renderRegisterPage("/register?ref=FRIEND2026");

    await fillCommonFields(user);
    await user.selectOptions(screen.getByLabelText("الصف الدراسي"), "1");
    await user.selectOptions(screen.getByLabelText("المحافظة"), "10");
    await user.selectOptions(await screen.findByLabelText("المركز"), "100");

    await user.click(screen.getByRole("button", { name: "إنشاء الحساب" }));

    await waitFor(() =>
      expect(apiClient.post).toHaveBeenCalledWith("/auth/register", {
        fullName: "خالد إبراهيم",
        email: "khaled@example.com",
        phone: undefined,
        password: "Passw0rd!",
        gradeId: 1,
        governorateId: 10,
        centerId: 100,
        referralCode: "FRIEND2026",
      })
    );
    expect(mockNavigate).toHaveBeenCalledWith("/dashboard", {
      replace: true,
      state: { referralApplied: true },
    });
  });

  it("تسجيل مدرس ناجح: بيبعت /auth/register-teacher من غير حقول الطالب", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { userId: 77, accessToken: "teacher-token", referralApplied: false },
    });

    const user = userEvent.setup();
    await renderRegisterPage();

    await user.click(screen.getByRole("button", { name: "مدرس" }));
    await fillCommonFields(user);

    await user.click(screen.getByRole("button", { name: "إنشاء الحساب" }));

    await waitFor(() =>
      expect(apiClient.post).toHaveBeenCalledWith("/auth/register-teacher", {
        fullName: "خالد إبراهيم",
        email: "khaled@example.com",
        phone: undefined,
        password: "Passw0rd!",
      })
    );
    expect(mockNavigate).toHaveBeenCalledWith("/dashboard", { replace: true });
  });

  it("تسجيل ولي أمر ناجح: بيبعت /auth/register-parent", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post).mockResolvedValueOnce({
      data: { userId: 88, accessToken: "parent-token", referralApplied: false },
    });

    const user = userEvent.setup();
    await renderRegisterPage();

    await user.click(screen.getByRole("button", { name: "ولي أمر" }));
    await fillCommonFields(user);

    await user.click(screen.getByRole("button", { name: "إنشاء الحساب" }));

    await waitFor(() =>
      expect(apiClient.post).toHaveBeenCalledWith("/auth/register-parent", {
        fullName: "خالد إبراهيم",
        email: "khaled@example.com",
        phone: undefined,
        password: "Passw0rd!",
      })
    );
    expect(mockNavigate).toHaveBeenCalledWith("/dashboard", { replace: true });
  });

  it("عند فشل التسجيل، بيعرض رسالة الخطأ ومايوديش لأي صفحة", async () => {
    const { apiClient } = await import("../../lib/api/client");
    vi.mocked(apiClient.post).mockRejectedValueOnce({
      response: { status: 400, data: { error: "البريد الإلكتروني مستخدم بالفعل" } },
    });

    const user = userEvent.setup();
    await renderRegisterPage();

    await user.click(screen.getByRole("button", { name: "ولي أمر" }));
    await fillCommonFields(user);
    await user.click(screen.getByRole("button", { name: "إنشاء الحساب" }));

    expect(await screen.findByText("البريد الإلكتروني مستخدم بالفعل")).toBeInTheDocument();
    expect(mockNavigate).not.toHaveBeenCalled();
  });
});
