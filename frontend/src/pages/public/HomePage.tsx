import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { motion, useReducedMotion, useScroll, useTransform } from "motion/react";
import {
  BookOpen,
  ChevronDown,
  ClipboardCheck,
  CreditCard,
  Flame,
  GraduationCap,
  Play,
  Radio,
  Search,
  Star,
} from "lucide-react";
import { fetchCourses, fetchFeaturedCourses } from "../../lib/api/courses";
import { fetchGrades, fetchSubjects, fetchSubscriptionPlans } from "../../lib/api/lookups";
import { fetchFeaturedReviews, fetchFeaturedTeachers, type FeaturedReview, type FeaturedTeacher } from "../../lib/api/home";
import type { CourseListItem, FeaturedCourse, Grade, Subject } from "../../types/course";
import type { SubscriptionPlan } from "../../types/payment";
import { CourseCard } from "../../components/CourseCard";
import { CourseGridSkeleton } from "../../components/CourseGridSkeleton";
import { AdsBanner } from "../../components/AdsBanner";
import { PlatformStatsStrip } from "../../components/PlatformStatsStrip";
import { Reveal } from "../../components/Reveal";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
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

// معاينة بصرية لكارت درس - عنصر التوقيع البصري في الهيرو، مش صورة استوك ولا شكل عام: بتحاكي
// نفس منطق كروت الكورسات الحقيقية في المنصة (badge المرحلة، اسم المدرس، التقييم) عشان الزائر
// يشوف من أول ثانية شكل المنتج الفعلي، مش وعد تسويقي مجرد
//
// الكارت بيميل ثلاثي الأبعاد (rotateX/rotateY) مربوط بتقدّم السكرول نفسه (useScroll) مش بحركة
// ثابتة بمجرد الظهور - يعني كل ما المستخدم ينزّل في الصفحة، الكارت بيدور بميل خفيف حواليه محاور
// X/Y زي إنه معلّق في فراغ ثلاثي الأبعاد حقيقي، والكارتين الخلفيين بيتحركوا بسرعات مختلفة
// (parallax) عشان يبقى فيه إحساس عمق واضح بين الطبقات
function HeroLessonMockup() {
  const { t } = useTranslation();
  const ref = useRef<HTMLDivElement>(null);
  const shouldReduceMotion = useReducedMotion();
  const { scrollYProgress } = useScroll({ target: ref, offset: ["start end", "end start"] });

  const rotateY = useTransform(scrollYProgress, [0, 1], [-14, 14]);
  const rotateX = useTransform(scrollYProgress, [0, 0.5, 1], [10, 0, -10]);
  const cardBackFarY = useTransform(scrollYProgress, [0, 1], [-30, 30]);
  const cardBackNearY = useTransform(scrollYProgress, [0, 1], [-16, 16]);

  if (shouldReduceMotion) {
    return (
      <div className="relative mx-auto w-full max-w-sm select-none py-4" aria-hidden="true">
        <div className="absolute inset-x-6 top-6 h-56 rotate-6 rounded-2xl bg-paper/10 ring-1 ring-paper/10" />
        <div className="absolute inset-x-3 top-3 h-56 -rotate-3 rounded-2xl bg-paper/15 ring-1 ring-paper/10" />
        <div className="relative overflow-hidden rounded-2xl bg-surface shadow-xl shadow-ink/20 ring-1 ring-ink/5">
          <div className="relative flex h-32 items-center justify-center bg-ink">
            <div className="flex h-12 w-12 items-center justify-center rounded-full bg-paper/95">
              <Play className="h-5 w-5 fill-ink text-ink" />
            </div>
            <span className="absolute top-3 start-3 inline-flex items-center gap-1.5 rounded-full bg-clay px-2.5 py-1 text-xs font-bold text-white">
              <Radio className="h-3 w-3 animate-pulse" />
              {t("home.heroMockup.liveNow")}
            </span>
          </div>
          <div className="p-4">
            <p className="font-display text-sm font-bold leading-snug text-ink">{t("home.heroMockup.lessonTitle")}</p>
            <div className="mt-2 flex items-center gap-1.5 text-xs text-slate">
              <GraduationCap className="h-3.5 w-3.5" />
              {t("home.heroMockup.teacherName")}
            </div>
            <div className="mt-3 h-1.5 w-full overflow-hidden rounded-full bg-ink/10">
              <div className="h-full w-2/3 rounded-full bg-pine" />
            </div>
            <p className="mt-1.5 text-xs text-slate">{t("home.heroMockup.progressLabel")}</p>
          </div>
        </div>
        <div className="absolute -bottom-2 -start-4 flex items-center gap-1.5 rounded-full bg-marker px-3 py-1.5 text-xs font-bold text-ink-solid shadow-lg">
          <StarRating rating={5} />
        </div>
      </div>
    );
  }

  return (
    <div ref={ref} className="relative mx-auto w-full max-w-sm select-none py-4" aria-hidden="true">
      {/* كارتين خلفيين مائلين - بيوحوا بوجود مكتبة دروس كاملة ورا الكارت الأساسي، وبيتحركوا
          رأسيًا بسرعات مختلفة عن بعض مع السكرول (الأبعد أسرع من الأقرب) عشان يبان فرق العمق */}
      <motion.div
        style={{ y: cardBackFarY }}
        className="absolute inset-x-6 top-6 h-56 rotate-6 rounded-2xl bg-paper/10 ring-1 ring-paper/10"
      />
      <motion.div
        style={{ y: cardBackNearY }}
        className="absolute inset-x-3 top-3 h-56 -rotate-3 rounded-2xl bg-paper/15 ring-1 ring-paper/10"
      />

      {/* الكارت الأساسي - بيميل ثلاثي الأبعاد حسب موضع الصفحة من السكرول */}
      <motion.div
        style={{ rotateX, rotateY, transformPerspective: 1400 }}
        className="relative overflow-hidden rounded-2xl bg-surface shadow-2xl shadow-ink/30 ring-1 ring-ink/5"
      >
        <div className="relative flex h-32 items-center justify-center bg-ink">
          <div className="flex h-12 w-12 items-center justify-center rounded-full bg-paper/95">
            <Play className="h-5 w-5 fill-ink text-ink" />
          </div>
          <span className="absolute top-3 start-3 inline-flex items-center gap-1.5 rounded-full bg-clay px-2.5 py-1 text-xs font-bold text-white">
            <Radio className="h-3 w-3 animate-pulse" />
            {t("home.heroMockup.liveNow")}
          </span>
        </div>
        <div className="p-4">
          <p className="font-display text-sm font-bold leading-snug text-ink">{t("home.heroMockup.lessonTitle")}</p>
          <div className="mt-2 flex items-center gap-1.5 text-xs text-slate">
            <GraduationCap className="h-3.5 w-3.5" />
            {t("home.heroMockup.teacherName")}
          </div>
          <div className="mt-3 h-1.5 w-full overflow-hidden rounded-full bg-ink/10">
            <div className="h-full w-2/3 rounded-full bg-pine" />
          </div>
          <p className="mt-1.5 text-xs text-slate">{t("home.heroMockup.progressLabel")}</p>
        </div>
      </motion.div>

      {/* شارة عائمة صغيرة بتلمّح لباقي المزايا (معاينة مجانية) من غير ما تتصادم بصريًا مع الكارت الأساسي */}
      <div className="absolute -bottom-2 -start-4 flex items-center gap-1.5 rounded-full bg-marker px-3 py-1.5 text-xs font-bold text-ink-solid shadow-lg">
        <StarRating rating={5} />
      </div>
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

  const howItWorksSteps = [
    { icon: BookOpen, title: t("home.howItWorks.step1Title"), desc: t("home.howItWorks.step1Desc") },
    { icon: CreditCard, title: t("home.howItWorks.step2Title"), desc: t("home.howItWorks.step2Desc") },
    { icon: ClipboardCheck, title: t("home.howItWorks.step3Title"), desc: t("home.howItWorks.step3Desc") },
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
  const [featuredCourses, setFeaturedCourses] = useState<FeaturedCourse[]>([]);
  const [openFaq, setOpenFaq] = useState<number | null>(null);

  useEffect(() => {
    fetchGrades().then(setGrades).catch(() => setGrades([]));
    fetchFeaturedTeachers().then(setTeachers).catch(() => setTeachers([]));
    fetchFeaturedReviews().then(setReviews).catch(() => setReviews([]));
    fetchSubscriptionPlans().then(setPlans).catch(() => setPlans([]));
    fetchFeaturedCourses().then(setFeaturedCourses).catch(() => setFeaturedCourses([]));
  }, []);

  useEffect(() => {
    fetchSubjects(gradeId ? Number(gradeId) : undefined)
      .then(setSubjects)
      .catch(() => setSubjects([]));
    // ملحوظة: مبقناش بنعمل setSubjectId("") هنا. لو عملناها هنا، الـ effect اللي بيجيب الكورسات
    // (اللي معتمد على subjectId) بيتنفّذ مرتين متتاليين لكل تغيير في المرحلة: مرة بقيمة subjectId
    // القديمة، ومرة تانية لما تتصفّر - يعني نداءين API متتاليين بدل واحد، وده اللي كان بيسبب
    // "تهنيج"/تقطيع محسوس (السبينر بيظهر ويختفي مرتين) عند تغيير المرحلة. دلوقتي بنصفّر subjectId
    // في نفس الـ onChange بتاع الـ Select (سطر أسفل)، عشان يتحدّث مع gradeId في نفس الرندر
    // ويبقى نداء واحد بس لجلب الكورسات.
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

  const shouldReduceMotion = useReducedMotion();
  const { scrollY } = useScroll();
  const heroBgY = useTransform(scrollY, [0, 800], [0, shouldReduceMotion ? 0 : 130]);

  return (
    <div>
      <Seo title={t("home.heroTitle1")} description={t("home.heroSubtitle")} />
      {/* Hero */}
      <section className="relative overflow-hidden bg-ink px-6 py-20 text-paper sm:py-24">
        {/* لمسة نسيج خفيفة في خلفية الهيرو بس (شعاعين باهتين من لون المارِكر) - تكسر رتابة اللون
            الغامق الصلد من غير ما تنافس النص أو تحتاج صورة خارجية. بتتحرك رأسيًا بتقدّم أبطأ
            من باقي الصفحة (parallax) مع أول سكرول من أعلى الصفحة، فبتدّي إحساس عمق خفيف
            من غير ما تشتت الانتباه عن العنوان والزرارين */}
        <motion.div
          className="pointer-events-none absolute inset-0 opacity-[0.15]"
          style={{
            y: heroBgY,
            background:
              "radial-gradient(ellipse 600px 400px at 15% 20%, var(--color-marker), transparent), radial-gradient(ellipse 500px 350px at 85% 80%, var(--color-pine), transparent)",
          }}
        />
        <div className="relative mx-auto grid max-w-6xl items-center gap-12 lg:grid-cols-[1.1fr_0.9fr]">
          <div className="text-center lg:text-start">
            <span className="mb-5 inline-flex items-center gap-1.5 rounded-full bg-paper/10 px-3.5 py-1.5 text-xs font-bold text-paper/90 ring-1 ring-paper/15">
              <GraduationCap className="h-3.5 w-3.5 text-marker" />
              {t("home.heroEyebrow")}
            </span>
            <h1 className="font-display text-4xl font-black leading-tight sm:text-5xl">
              {t("home.heroTitle1")}
              <br />
              <span className="highlight-mark text-marker">{t("home.heroTitle2")}</span>
            </h1>
            <p className="mx-auto mt-6 max-w-xl text-lg text-paper/80 lg:mx-0">{t("home.heroSubtitle")}</p>

            <div className="mt-8 flex flex-col items-center gap-3 sm:flex-row sm:justify-center lg:justify-start">
              <Link to="/register">
                <Button variant="secondary" size="lg">
                  {t("home.heroCtaPrimary")}
                </Button>
              </Link>
              <button
                type="button"
                onClick={() => coursesSectionRef.current?.scrollIntoView({ behavior: "smooth", block: "start" })}
                className="inline-flex items-center justify-center gap-2 rounded-xl border-2 border-paper/25 px-7 py-3.5 text-lg font-display font-bold text-paper transition-colors hover:bg-paper/10"
              >
                {t("home.heroCtaSecondary")}
              </button>
            </div>

            <p className="mt-6 text-sm text-paper/60">
              {t("home.alreadyHaveAccount")}{" "}
              <Link to="/login" className="font-bold text-paper underline decoration-marker/60 underline-offset-4 hover:text-marker">
                {t("nav.login")}
              </Link>
              <span className="mx-2 text-paper/30">·</span>
              <Link
                to="/register?tab=teacher"
                className="font-bold text-paper/70 underline decoration-paper/30 underline-offset-4 hover:text-paper"
              >
                {t("home.heroBecomeTeacher")}
              </Link>
            </p>
          </div>

          <HeroLessonMockup />
        </div>
      </section>

      <PlatformStatsStrip />

      <AdsBanner />

      {/* How it works */}
      <section className="mx-auto max-w-6xl px-6 py-16">
        <Reveal>
          <div className="mx-auto max-w-2xl text-center">
            <h2 className="font-display text-2xl font-extrabold text-ink">{t("home.howItWorksTitle")}</h2>
            <p className="mt-2 text-slate">{t("home.howItWorksSubtitle")}</p>
          </div>
        </Reveal>
        <div className="mt-10 grid grid-cols-1 gap-6 sm:grid-cols-3">
          {howItWorksSteps.map((step, i) => (
            <Reveal key={i} variant="tilt" delayMs={i * 120} className="relative text-center sm:text-start">
              <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl bg-marker/15 text-marker-dark sm:mx-0">
                <step.icon className="h-6 w-6" />
              </div>
              <p className="mt-4 font-display text-lg font-bold text-ink">
                <span className="me-1.5 text-marker-dark">{i + 1}.</span>
                {step.title}
              </p>
              <p className="mt-1.5 text-sm leading-relaxed text-slate">{step.desc}</p>
            </Reveal>
          ))}
        </div>
      </section>

      {/* Featured Courses - "الأكثر طلبًا" مرتبة بعدد الاشتراكات الفعلي من الباك اند، مش قايمة
          يدوية أو ترتيب عشوائي - بتدّي الزائر لمحة عن أفضل محتوى قبل ما يدخل في الفلاتر */}
      {featuredCourses.length > 0 && (
        <section className="bg-paper-dim/40 px-6 py-16">
          <div className="mx-auto max-w-6xl">
            <Reveal>
              <div className="mb-8 flex items-center justify-center gap-2">
                <Flame className="h-6 w-6 text-clay" />
                <h2 className="font-display text-2xl font-extrabold text-ink">{t("home.featuredCourses")}</h2>
              </div>
            </Reveal>
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
              {featuredCourses.map((course, i) => (
                <Reveal key={course.id} variant="tilt" delayMs={Math.min(i * 80, 320)} className="h-full">
                  <CourseCard course={course} />
                </Reveal>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* Catalog */}
      <section ref={coursesSectionRef} className="mx-auto max-w-6xl px-6 py-12">
        <Card className="mb-8 p-5">
          <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
            <div>
              <h2 className="font-display text-2xl font-extrabold text-ink">{t("home.browseSubjects")}</h2>
              <p className="mt-1 text-sm text-slate">{t("home.browseSubjectsSubtitle")}</p>
            </div>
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
              <Select
                value={gradeId}
                onChange={(e) => {
                  setGradeId(e.target.value);
                  setSubjectId("");
                }}
                className="min-w-40"
              >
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
        </Card>

        {isLoading ? (
          <CourseGridSkeleton />
        ) : courses.length === 0 ? (
          <p className="py-20 text-center text-slate">{t("home.noCourses")}</p>
        ) : (
          <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {courses.map((course, i) => (
              <Reveal key={course.id} variant="tilt" delayMs={Math.min(i * 80, 320)} className="h-full">
                <CourseCard course={course} />
              </Reveal>
            ))}
          </div>
        )}
      </section>

      {/* Featured Teachers */}
      {teachers.length > 0 && (
        <section className="bg-paper-dim/40 px-6 py-16">
          <div className="mx-auto max-w-6xl">
            <Reveal>
              <h2 className="mb-8 text-center font-display text-2xl font-extrabold text-ink">{t("home.featuredTeachers")}</h2>
            </Reveal>
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
              {teachers.map((tItem, i) => (
                <Reveal key={tItem.teacherId} variant="tilt" delayMs={Math.min(i * 90, 320)} className="h-full">
                  <Link to={`/teachers/${tItem.teacherId}`} className="block h-full">
                    <Card className="h-full p-6 text-center transition-shadow hover:shadow-md">
                      <div className="mx-auto flex h-16 w-16 items-center justify-center rounded-full bg-marker/20 text-2xl font-extrabold text-marker-dark">
                        {tItem.profileImageUrl ? (
                          <img
                            src={tItem.profileImageUrl}
                            alt={tItem.fullName}
                            loading="lazy"
                            decoding="async"
                            width={64}
                            height={64}
                            className="h-16 w-16 rounded-full object-cover"
                          />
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
                </Reveal>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* Reviews */}
      {reviews.length > 0 && (
        <section className="px-6 py-16">
          <div className="mx-auto max-w-6xl">
            <Reveal>
              <h2 className="mb-8 text-center font-display text-2xl font-extrabold text-ink">{t("home.studentReviews")}</h2>
            </Reveal>
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
              {reviews.map((r, i) => (
                <Reveal key={i} variant="tilt" delayMs={Math.min(i * 90, 320)} className="h-full">
                  <Card className="h-full p-6">
                    <StarRating rating={r.rating} />
                    <p className="mt-3 text-ink/80">"{r.comment}"</p>
                    <p className="mt-4 text-sm font-bold text-ink">{r.studentName}</p>
                    <p className="text-xs text-slate">
                      {r.courseTitle} · {r.teacherName}
                    </p>
                  </Card>
                </Reveal>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* Pricing */}
      {plans.length > 0 && (
        <section className="bg-paper-dim/40 px-6 py-16">
          <div className="mx-auto max-w-4xl text-center">
            <Reveal>
              <h2 className="font-display text-2xl font-extrabold text-ink">{t("home.pricingTitle")}</h2>
              <p className="mt-2 text-slate">{t("home.pricingSubtitle")}</p>
            </Reveal>
            <div className="mt-8 grid grid-cols-1 gap-4 sm:grid-cols-3">
              {plans.map((p, i) => (
                <Reveal key={p.id} variant="tilt" delayMs={Math.min(i * 100, 300)} className="h-full">
                  <Card className="h-full p-6">
                    <p className="font-display text-lg font-bold text-ink">{p.name}</p>
                    <p className="mt-1 text-sm text-slate">{t("home.months", { count: p.durationMonths })}</p>
                  </Card>
                </Reveal>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* FAQ */}
      <section className="px-6 py-16">
        <div className="mx-auto max-w-2xl">
          <Reveal>
            <h2 className="mb-8 text-center font-display text-2xl font-extrabold text-ink">{t("home.faqTitle")}</h2>
          </Reveal>
          <div className="space-y-3">
            {faqItems.map((item, i) => (
              <Reveal key={i} delayMs={Math.min(i * 80, 240)}>
                <Card className="overflow-hidden p-0">
                  <button
                    onClick={() => setOpenFaq(openFaq === i ? null : i)}
                    className="flex w-full items-center justify-between p-4 text-start font-bold text-ink"
                  >
                    {item.q}
                    <ChevronDown className={`h-4 w-4 shrink-0 transition-transform ${openFaq === i ? "rotate-180" : ""}`} />
                  </button>
                  {openFaq === i && <p className="border-t border-ink/10 p-4 text-sm text-slate">{item.a}</p>}
                </Card>
              </Reveal>
            ))}
          </div>
        </div>
      </section>

      {/* Closing CTA - نفس لون الهيرو (ink) عشان تبقى نهاية الصفحة "bookend" بصري لبدايتها،
          ودعوة أخيرة للتسجيل بعد ما الزائر شاف المواد والمدرسين والتقييمات والأسعار */}
      <section className="bg-ink px-6 py-16 text-center text-paper">
        <Reveal variant="tilt">
          <h2 className="font-display text-2xl font-extrabold sm:text-3xl">{t("home.closingCtaTitle")}</h2>
          <p className="mx-auto mt-2 max-w-md text-paper/75">{t("home.closingCtaSubtitle")}</p>
          <Link to="/register" className="mt-6 inline-block">
            <Button variant="secondary" size="lg">
              {t("home.closingCtaButton")}
            </Button>
          </Link>
        </Reveal>
      </section>
    </div>
  );
}
