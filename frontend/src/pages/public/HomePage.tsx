import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ChevronDown, GraduationCap, Search, Star } from "lucide-react";
import { fetchCourses } from "../../lib/api/courses";
import { fetchGrades, fetchSubjects, fetchSubscriptionPlans } from "../../lib/api/lookups";
import { fetchFeaturedReviews, fetchFeaturedTeachers, type FeaturedReview, type FeaturedTeacher } from "../../lib/api/home";
import type { CourseListItem, Grade, Subject } from "../../types/course";
import type { SubscriptionPlan } from "../../types/payment";
import { CourseCard } from "../../components/CourseCard";
import { AdsBanner } from "../../components/AdsBanner";
import { Card } from "../../components/ui/Card";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Spinner } from "../../components/ui/Spinner";
import { Seo } from "../../components/Seo";

function StarRating({ rating }: { rating: number }) {
  return (
    <div className="flex items-center gap-0.5">
      {[1, 2, 3, 4, 5].map((i) => (
        <Star key={i} className={`h-4 w-4 ${i <= Math.round(rating) ? "fill-marker text-marker" : "text-ink/15"}`} />
      ))}
    </div>
  );
}

export function HomePage() {
  const { t } = useTranslation();
  const faqItems = [
    { q: t("home.faq.q1"), a: t("home.faq.a1") },
    { q: t("home.faq.q2"), a: t("home.faq.a2") },
    { q: t("home.faq.q3"), a: t("home.faq.a3") },
    { q: t("home.faq.q4"), a: t("home.faq.a4") },
  ];

  const [grades, setGrades] = useState<Grade[]>([]);
  const [subjects, setSubjects] = useState<Subject[]>([]);
  const [courses, setCourses] = useState<CourseListItem[]>([]);
  const [gradeId, setGradeId] = useState<string>("");
  const [subjectId, setSubjectId] = useState<string>("");
  const [searchParams] = useSearchParams();
  const [searchInput, setSearchInput] = useState(() => searchParams.get("search") ?? "");
  const [search, setSearch] = useState(() => searchParams.get("search") ?? "");
  const [isLoading, setIsLoading] = useState(true);
  const coursesSectionRef = useRef<HTMLDivElement>(null);

  // لو المستخدم جاي من رابط فيه ?search=... (زي "عرض كل النتائج" في البحث الموحّد بالهيدر)،
  // ننزّل تلقائي لقسم المواد عشان يشوف نتيجة بحثه على طول من غير ما يقلّب في الصفحة
  useEffect(() => {
    const term = searchParams.get("search");
    if (term) {
      setSearchInput(term);
      setSearch(term);
      coursesSectionRef.current?.scrollIntoView({ behavior: "smooth", block: "start" });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [searchParams]);

  const [teachers, setTeachers] = useState<FeaturedTeacher[]>([]);
  const [reviews, setReviews] = useState<FeaturedReview[]>([]);
  const [plans, setPlans] = useState<SubscriptionPlan[]>([]);
  const [openFaq, setOpenFaq] = useState<number | null>(null);

  useEffect(() => {
    fetchGrades().then(setGrades).catch(() => setGrades([]));
    fetchFeaturedTeachers().then(setTeachers).catch(() => setTeachers([]));
    fetchFeaturedReviews().then(setReviews).catch(() => setReviews([]));
    fetchSubscriptionPlans().then(setPlans).catch(() => setPlans([]));
  }, []);

  useEffect(() => {
    fetchSubjects(gradeId ? Number(gradeId) : undefined)
      .then(setSubjects)
      .catch(() => setSubjects([]));
    setSubjectId("");
  }, [gradeId]);

  useEffect(() => {
    // تأخير بسيط (Debounce) قبل ما نبعت نداء البحث - عشان منبعتش نداء API مع كل حرف يكتبه المستخدم
    const timeout = setTimeout(() => setSearch(searchInput.trim()), 400);
    return () => clearTimeout(timeout);
  }, [searchInput]);

  useEffect(() => {
    setIsLoading(true);
    fetchCourses({
      gradeId: gradeId ? Number(gradeId) : undefined,
      subjectId: subjectId ? Number(subjectId) : undefined,
      search: search || undefined,
    })
      .then(setCourses)
      .catch(() => setCourses([]))
      .finally(() => setIsLoading(false));
  }, [gradeId, subjectId, search]);

  return (
    <div>
      <Seo title={t("home.heroTitle1")} description={t("home.heroSubtitle")} />
      {/* Hero */}
      <section className="bg-ink px-6 py-20 text-paper">
        <div className="mx-auto max-w-4xl text-center">
          <h1 className="font-display text-4xl font-black leading-tight sm:text-5xl">
            {t("home.heroTitle1")}
            <br />
            <span className="highlight-mark text-marker">{t("home.heroTitle2")}</span>
          </h1>
          <p className="mx-auto mt-6 max-w-xl text-lg text-paper/80">{t("home.heroSubtitle")}</p>
        </div>
      </section>

      <AdsBanner />

      {/* Catalog */}
      <section ref={coursesSectionRef} className="mx-auto max-w-6xl px-6 py-12">
        <div className="mb-8 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
          <h2 className="font-display text-2xl font-extrabold text-ink">{t("home.browseSubjects")}</h2>
          <div className="flex flex-wrap gap-3">
            <div className="relative">
              <Search className="pointer-events-none absolute inset-y-0 start-3 my-auto h-4 w-4 text-slate/60" />
              <Input
                value={searchInput}
                onChange={(e) => setSearchInput(e.target.value)}
                placeholder={t("home.searchPlaceholder")}
                className="w-full min-w-52 ps-9"
              />
            </div>
            <Select value={gradeId} onChange={(e) => setGradeId(e.target.value)} className="min-w-40">
              <option value="">{t("home.allGrades")}</option>
              {grades.map((g) => (
                <option key={g.id} value={g.id}>
                  {g.name}
                </option>
              ))}
            </Select>
            <Select value={subjectId} onChange={(e) => setSubjectId(e.target.value)} className="min-w-40">
              <option value="">{t("home.allSubjects")}</option>
              {subjects.map((s) => (
                <option key={s.id} value={s.id}>
                  {s.name}
                </option>
              ))}
            </Select>
          </div>
        </div>

        {isLoading ? (
          <div className="flex justify-center py-20">
            <Spinner className="h-8 w-8" />
          </div>
        ) : courses.length === 0 ? (
          <p className="py-20 text-center text-slate">{t("home.noCourses")}</p>
        ) : (
          <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {courses.map((course) => (
              <CourseCard key={course.id} course={course} />
            ))}
          </div>
        )}
      </section>

      {/* Featured Teachers */}
      {teachers.length > 0 && (
        <section className="bg-paper-dim/40 px-6 py-16">
          <div className="mx-auto max-w-6xl">
            <h2 className="mb-8 text-center font-display text-2xl font-extrabold text-ink">{t("home.featuredTeachers")}</h2>
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
              {teachers.map((tItem) => (
                <Link key={tItem.teacherId} to={`/teachers/${tItem.teacherId}`}>
                  <Card className="h-full p-6 text-center transition-shadow hover:shadow-md">
                    <div className="mx-auto flex h-16 w-16 items-center justify-center rounded-full bg-marker/20 text-2xl font-extrabold text-marker-dark">
                      {tItem.profileImageUrl ? (
                        <img src={tItem.profileImageUrl} alt={tItem.fullName} className="h-16 w-16 rounded-full object-cover" />
                      ) : (
                        <GraduationCap className="h-8 w-8" />
                      )}
                    </div>
                    <h3 className="mt-3 font-display text-lg font-bold text-ink">{tItem.fullName}</h3>
                    {tItem.bio && <p className="mt-1 line-clamp-2 text-sm text-slate">{tItem.bio}</p>}
                    <div className="mt-3 flex items-center justify-center gap-2">
                      {tItem.averageRating !== null ? (
                        <>
                          <StarRating rating={tItem.averageRating} />
                          <span className="text-xs text-slate">({tItem.reviewsCount})</span>
                        </>
                      ) : (
                        <span className="text-xs text-slate">{t("home.coursesCount", { count: tItem.coursesCount })}</span>
                      )}
                    </div>
                  </Card>
                </Link>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* Reviews */}
      {reviews.length > 0 && (
        <section className="px-6 py-16">
          <div className="mx-auto max-w-6xl">
            <h2 className="mb-8 text-center font-display text-2xl font-extrabold text-ink">{t("home.studentReviews")}</h2>
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
              {reviews.map((r, i) => (
                <Card key={i} className="p-6">
                  <StarRating rating={r.rating} />
                  <p className="mt-3 text-ink/80">"{r.comment}"</p>
                  <p className="mt-4 text-sm font-bold text-ink">{r.studentName}</p>
                  <p className="text-xs text-slate">
                    {r.courseTitle} · {r.teacherName}
                  </p>
                </Card>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* Pricing */}
      {plans.length > 0 && (
        <section className="bg-paper-dim/40 px-6 py-16">
          <div className="mx-auto max-w-4xl text-center">
            <h2 className="font-display text-2xl font-extrabold text-ink">{t("home.pricingTitle")}</h2>
            <p className="mt-2 text-slate">{t("home.pricingSubtitle")}</p>
            <div className="mt-8 grid grid-cols-1 gap-4 sm:grid-cols-3">
              {plans.map((p) => (
                <Card key={p.id} className="p-6">
                  <p className="font-display text-lg font-bold text-ink">{p.name}</p>
                  <p className="mt-1 text-sm text-slate">{t("home.months", { count: p.durationMonths })}</p>
                </Card>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* FAQ */}
      <section className="px-6 py-16">
        <div className="mx-auto max-w-2xl">
          <h2 className="mb-8 text-center font-display text-2xl font-extrabold text-ink">{t("home.faqTitle")}</h2>
          <div className="space-y-3">
            {faqItems.map((item, i) => (
              <Card key={i} className="overflow-hidden p-0">
                <button
                  onClick={() => setOpenFaq(openFaq === i ? null : i)}
                  className="flex w-full items-center justify-between p-4 text-start font-bold text-ink"
                >
                  {item.q}
                  <ChevronDown className={`h-4 w-4 shrink-0 transition-transform ${openFaq === i ? "rotate-180" : ""}`} />
                </button>
                {openFaq === i && <p className="border-t border-ink/10 p-4 text-sm text-slate">{item.a}</p>}
              </Card>
            ))}
          </div>
        </div>
      </section>
    </div>
  );
}
