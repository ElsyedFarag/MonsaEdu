import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { HomePage } from "./HomePage";
import { LanguageProvider } from "../../lib/i18n/LanguageContext";
import "../../lib/i18n/i18n";

vi.mock("../../lib/api/courses", () => ({ fetchCourses: vi.fn(), fetchFeaturedCourses: vi.fn() }));
vi.mock("../../lib/api/lookups", () => ({
  fetchGrades: vi.fn(),
  fetchSubjects: vi.fn(),
  fetchSubscriptionPlans: vi.fn(),
  // AdsBanner بيستخدمها - مش جزء من السلوك اللي بنختبره هنا، فبنرجّع مصفوفة فاضية بس عشان
  // AdsBanner يعرض null من غير أي إعلانات، من غير ما نضطر نعمل mock كامل لمكون تاني
  fetchActiveAds: vi.fn(),
}));
vi.mock("../../lib/api/home", () => ({
  fetchFeaturedTeachers: vi.fn(),
  fetchFeaturedReviews: vi.fn(),
  fetchPlatformStats: vi.fn(),
}));
// وشيك بمكونات المصادقة والويشليست عشان CourseCard يقدر يترندر من غير AuthProvider حقيقي
vi.mock("../../lib/auth/useAuth", () => ({ useAuth: () => ({ user: null }) }));
vi.mock("../../lib/wishlist/useWishlist", () => ({
  useWishlist: () => ({ isWishlisted: false, toggle: vi.fn() }),
}));

const GRADES = [{ id: 1, name: "الصف الأول الثانوي", level: 1 }];
const COURSES = [
  {
    id: 10,
    title: "أساسيات الفيزياء",
    coverImageUrl: null,
    price: 300,
    teacherName: "أ. كريم",
    subjectName: "فيزياء",
    gradeName: "الصف الأول الثانوي",
    averageRating: 4.2,
    reviewsCount: 5,
  },
];

async function renderHomePage(overrides?: {
  courses?: typeof COURSES;
  featuredCourses?: typeof COURSES;
  platformStats?: { studentsCount: number; teachersCount: number; coursesCount: number; subscriptionsCount: number };
}) {
  const { fetchCourses, fetchFeaturedCourses } = await import("../../lib/api/courses");
  const { fetchGrades, fetchSubjects, fetchSubscriptionPlans, fetchActiveAds } = await import(
    "../../lib/api/lookups"
  );
  const { fetchFeaturedTeachers, fetchFeaturedReviews, fetchPlatformStats } = await import("../../lib/api/home");

  vi.mocked(fetchCourses).mockResolvedValue((overrides?.courses ?? COURSES) as never);
  vi.mocked(fetchFeaturedCourses).mockResolvedValue((overrides?.featuredCourses ?? []) as never);
  vi.mocked(fetchGrades).mockResolvedValue(GRADES as never);
  vi.mocked(fetchSubjects).mockResolvedValue([] as never);
  vi.mocked(fetchSubscriptionPlans).mockResolvedValue([] as never);
  vi.mocked(fetchActiveAds).mockResolvedValue([] as never);
  vi.mocked(fetchFeaturedTeachers).mockResolvedValue([] as never);
  vi.mocked(fetchFeaturedReviews).mockResolvedValue([] as never);
  vi.mocked(fetchPlatformStats).mockResolvedValue(
    overrides?.platformStats ?? { studentsCount: 0, teachersCount: 0, coursesCount: 0, subscriptionsCount: 0 }
  );

  const utils = render(
    <MemoryRouter initialEntries={["/"]}>
      <LanguageProvider>
        <HomePage />
      </LanguageProvider>
    </MemoryRouter>
  );
  // بننتظر إما الكورس يظهر (الحالة العادية) أو رسالة "مفيش مواد" (الحالة الفارغة) - أيهما يحصل
  await screen.findByText((overrides?.courses ?? COURSES).length > 0 ? "أساسيات الفيزياء" : "مفيش مواد متاحة بالفلاتر دي دلوقتي.");
  return utils;
}

describe("HomePage", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("بيعرض عنوان الهيرو وأزرار الدعوة للتسجيل والتصفح", async () => {
    await renderHomePage();

    expect(screen.getByRole("link", { name: "ابدأ التعلم مجانًا" })).toHaveAttribute("href", "/register");
    expect(screen.getByRole("button", { name: "تصفح المواد" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "مدرّس؟ سجّل واعرض مادتك" })).toHaveAttribute(
      "href",
      "/register?tab=teacher"
    );
  });

  it("بيعرض رابط تسجيل الدخول للمستخدمين اللي عندهم حساب بالفعل", async () => {
    await renderHomePage();
    expect(screen.getByRole("link", { name: "تسجيل الدخول" })).toHaveAttribute("href", "/login");
  });

  it("بيعرض قسم خطوات البدء الثلاث", async () => {
    await renderHomePage();

    expect(screen.getByText("تبدأ إزاي؟")).toBeInTheDocument();
    expect(screen.getByText("اختار مادتك ومدرسك")).toBeInTheDocument();
    expect(screen.getByText("اشترك وابدأ فورًا")).toBeInTheDocument();
    expect(screen.getByText("ذاكر وتابع تقدمك")).toBeInTheDocument();
  });

  it("بيعرض الكورسات اللي رجعت من الـ API", async () => {
    await renderHomePage();
    expect(screen.getByText("أساسيات الفيزياء")).toBeInTheDocument();
  });

  it("عند اختيار مرحلة، بيبعت gradeId الصح لـ fetchCourses وبيصفّر subjectId", async () => {
    const { fetchCourses } = await import("../../lib/api/courses");
    const user = userEvent.setup();
    await renderHomePage();

    await user.selectOptions(screen.getByDisplayValue("كل المراحل"), "1");

    await waitFor(() =>
      expect(fetchCourses).toHaveBeenLastCalledWith(
        expect.objectContaining({ gradeId: 1, subjectId: undefined })
      )
    );
  });

  it("لو مفيش كورسات مطابقة، بيعرض رسالة فارغة", async () => {
    await renderHomePage({ courses: [] });
    expect(screen.getByText("مفيش مواد متاحة بالفلاتر دي دلوقتي.")).toBeInTheDocument();
  });

  it("بيعرض قسم المواد الأكثر طلبًا لو الـ API رجّع بيانات فيه", async () => {
    const featured = [{ ...COURSES[0], id: 99, title: "أشهر مادة في المنصة", subscribersCount: 120 }];
    await renderHomePage({ featuredCourses: featured as never });

    expect(screen.getByText("الأكثر طلبًا")).toBeInTheDocument();
    expect(screen.getByText("أشهر مادة في المنصة")).toBeInTheDocument();
  });

  it("مايعرضش قسم الأكثر طلبًا خالص لو الـ API رجّع مصفوفة فاضية", async () => {
    await renderHomePage();
    expect(screen.queryByText("الأكثر طلبًا")).not.toBeInTheDocument();
  });

  it("بيعرض شريط الإحصائيات الحقيقي لما الـ API يرجّع أرقام فعلية", async () => {
    await renderHomePage({
      platformStats: { studentsCount: 1250, teachersCount: 42, coursesCount: 8, subscriptionsCount: 900 },
    });

    expect(screen.getByText("1.3K+")).toBeInTheDocument();
    expect(screen.getByText("42")).toBeInTheDocument();
    expect(screen.getByText("8")).toBeInTheDocument();
  });

  it("بيخفي شريط الإحصائيات خالص لو كل الأرقام صفر (منصة جديدة فاضية)", async () => {
    await renderHomePage();
    expect(screen.queryByText("طالب")).not.toBeInTheDocument();
  });
});
