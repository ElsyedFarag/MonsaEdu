import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { CheckoutPage } from "./CheckoutPage";
import "../../lib/i18n/i18n";

vi.mock("../../lib/api/courses", () => ({ fetchCourseById: vi.fn() }));
vi.mock("../../lib/api/lookups", () => ({ fetchSubscriptionPlans: vi.fn() }));
vi.mock("../../lib/api/payments", () => ({
  fetchEnabledPaymentMethods: vi.fn(),
  initiatePayment: vi.fn(),
}));
vi.mock("../../lib/api/referral", () => ({ fetchMyReferralOverview: vi.fn() }));
vi.mock("../../lib/api/client", () => ({
  getApiErrorMessage: vi.fn((err: unknown) => {
    const e = err as { response?: { data?: { error?: string } } };
    return e?.response?.data?.error ?? "حدث خطأ غير متوقع. حاول مرة أخرى.";
  }),
}));

const COURSE = {
  id: 5,
  title: "أساسيات الفيزياء",
  description: null,
  coverImageUrl: null,
  price: 500,
  teacherId: 1,
  teacherName: "أ. كريم",
  subjectId: 1,
  subjectName: "فيزياء",
  gradeId: 1,
  gradeName: "الصف الأول الثانوي",
  isPublished: true,
  averageRating: 4.5,
  reviewsCount: 10,
  lessons: [],
};

const PLANS = [
  { id: 1, name: "شهر واحد", durationMonths: 1 },
  { id: 2, name: "3 شهور", durationMonths: 3 },
];

const METHODS = [
  { method: "Card" as const, displayNameAr: null, instructions: null },
  { method: "BankTransfer" as const, displayNameAr: null, instructions: "حوّل على الحساب رقم 123" },
];

async function renderCheckoutPage(overrides?: { walletBalance?: number }) {
  const { fetchCourseById } = await import("../../lib/api/courses");
  const { fetchSubscriptionPlans } = await import("../../lib/api/lookups");
  const { fetchEnabledPaymentMethods } = await import("../../lib/api/payments");
  const { fetchMyReferralOverview } = await import("../../lib/api/referral");

  vi.mocked(fetchCourseById).mockResolvedValue(COURSE as never);
  vi.mocked(fetchSubscriptionPlans).mockResolvedValue(PLANS as never);
  vi.mocked(fetchEnabledPaymentMethods).mockResolvedValue(METHODS as never);
  vi.mocked(fetchMyReferralOverview).mockResolvedValue({
    walletBalance: overrides?.walletBalance ?? 0,
  } as never);

  const utils = render(
    <MemoryRouter initialEntries={["/checkout/5"]}>
      <Routes>
        <Route path="/checkout/:courseId" element={<CheckoutPage />} />
      </Routes>
    </MemoryRouter>
  );
  await screen.findByRole("button", { name: "متابعة للدفع" });
  return utils;
}

describe("CheckoutPage", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("بيعرض اسم الكورس وخطط الاشتراك وطرق الدفع المفعّلة", async () => {
    await renderCheckoutPage();

    expect(screen.getByText("أساسيات الفيزياء")).toBeInTheDocument();
    const planSelect = screen.getByLabelText("مدة الاشتراك") as HTMLSelectElement;
    expect(planSelect.value).toBe("1");
    expect(screen.getByText("بطاقة بنكية")).toBeInTheDocument();
    expect(screen.getByText("تحويل بنكي")).toBeInTheDocument();
  });

  it("مايعرضش خانة رصيد المحفظة لو الرصيد صفر", async () => {
    await renderCheckoutPage();
    expect(screen.queryByText(/رصيد محفظة الإحالة/)).not.toBeInTheDocument();
  });

  it("بيعرض خانة رصيد المحفظة وبيبعت useWalletCredit صح لما تتفعّل", async () => {
    const { initiatePayment } = await import("../../lib/api/payments");
    vi.mocked(initiatePayment).mockResolvedValue({
      paymentId: 1,
      originalAmount: 500,
      discountAmount: 0,
      referralCreditUsed: 150,
      finalAmount: 350,
      redirectUrl: null,
    });

    const user = userEvent.setup();
    await renderCheckoutPage({ walletBalance: 150 });

    const walletCheckbox = await screen.findByRole("checkbox");
    await user.click(walletCheckbox);
    await user.click(screen.getByRole("button", { name: "متابعة للدفع" }));

    await waitFor(() =>
      expect(initiatePayment).toHaveBeenCalledWith(
        expect.objectContaining({ useWalletCredit: true })
      )
    );
  });

  it("عند اختيار طريقة دفع فيها تعليمات، بتظهر تعليماتها", async () => {
    const user = userEvent.setup();
    await renderCheckoutPage();

    await user.selectOptions(screen.getByLabelText("طريقة الدفع"), "BankTransfer");

    expect(screen.getByText("حوّل على الحساب رقم 123")).toBeInTheDocument();
  });

  it("بيبعت كود الخصم لو المستخدم كتب واحد", async () => {
    const { initiatePayment } = await import("../../lib/api/payments");
    vi.mocked(initiatePayment).mockResolvedValue({
      paymentId: 2,
      originalAmount: 500,
      discountAmount: 50,
      referralCreditUsed: 0,
      finalAmount: 450,
      redirectUrl: "https://gateway.example.com/pay/abc",
    });
    // jsdom بيرفض التنقل الحقيقي (window.location.href =) - بنستبدل الكائن كله عن طريق
    // defineProperty (بدل إعادة تعيين window.location مباشرة، اللي بيدّي خطأ TypeScript لأن
    // location معرّف كنوع خاص مش قابل للاستبدال بكائن عادي) عشان نتأكد من الرابط اللي هيتحصل
    // توجيه ليه من غير ما نعمل تنقل فعلي في بيئة الاختبار
    const originalLocation = window.location;
    Object.defineProperty(window, "location", {
      writable: true,
      configurable: true,
      value: { ...originalLocation, href: "" },
    });

    const user = userEvent.setup();
    await renderCheckoutPage();

    await user.type(screen.getByLabelText("كود الخصم (اختياري)"), "SAVE50");
    await user.click(screen.getByRole("button", { name: "متابعة للدفع" }));

    await waitFor(() =>
      expect(initiatePayment).toHaveBeenCalledWith(
        expect.objectContaining({ courseId: 5, planId: 1, couponCode: "SAVE50" })
      )
    );
    await waitFor(() => expect(window.location.href).toBe("https://gateway.example.com/pay/abc"));

    Object.defineProperty(window, "location", {
      writable: true,
      configurable: true,
      value: originalLocation,
    });
  });

  it("لو النتيجة بدون redirectUrl (كوبون خصم كامل)، بيعرض رسالة التفعيل المجاني", async () => {
    const { initiatePayment } = await import("../../lib/api/payments");
    vi.mocked(initiatePayment).mockResolvedValue({
      paymentId: 3,
      originalAmount: 500,
      discountAmount: 500,
      referralCreditUsed: 0,
      finalAmount: 0,
      redirectUrl: null,
    });

    const user = userEvent.setup();
    await renderCheckoutPage();

    await user.type(screen.getByLabelText("كود الخصم (اختياري)"), "FREE100");
    await user.click(screen.getByRole("button", { name: "متابعة للدفع" }));

    expect(await screen.findByText("تم تفعيل اشتراكك مجانًا بالكوبون المستخدم.")).toBeInTheDocument();
  });

  it("لو النتيجة بدون redirectUrl (تحويل بنكي يدوي)، بيعرض رسالة انتظار المراجعة", async () => {
    const { initiatePayment } = await import("../../lib/api/payments");
    vi.mocked(initiatePayment).mockResolvedValue({
      paymentId: 4,
      originalAmount: 500,
      discountAmount: 0,
      referralCreditUsed: 0,
      finalAmount: 500,
      redirectUrl: null,
    });

    const user = userEvent.setup();
    await renderCheckoutPage();

    await user.selectOptions(screen.getByLabelText("طريقة الدفع"), "BankTransfer");
    await user.click(screen.getByRole("button", { name: "متابعة للدفع" }));

    expect(
      await screen.findByText("طلبك مسجّل وفي انتظار مراجعة الإدارة لتأكيد استلام التحويل البنكي.")
    ).toBeInTheDocument();
  });

  it("عند فشل بدء عملية الدفع، بيعرض رسالة الخطأ ومايعملش أي توجيه", async () => {
    const { initiatePayment } = await import("../../lib/api/payments");
    vi.mocked(initiatePayment).mockRejectedValue({
      response: { status: 400, data: { error: "كود الخصم غير صالح" } },
    });

    const user = userEvent.setup();
    await renderCheckoutPage();

    await user.click(screen.getByRole("button", { name: "متابعة للدفع" }));

    expect(await screen.findByText("كود الخصم غير صالح")).toBeInTheDocument();
    // الفورم لازم يفضل ظاهر (مفيش invoice اتعمل)، عشان المستخدم يقدر يحاول تاني
    expect(screen.getByRole("button", { name: "متابعة للدفع" })).toBeInTheDocument();
  });
});
