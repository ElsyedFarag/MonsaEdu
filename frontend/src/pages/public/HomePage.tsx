import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { motion, useReducedMotion, type Variants } from "motion/react";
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
import { useLanguage } from "../../lib/i18n/useLanguage";

function StarRating({ rating }: { rating: number }) {
  return (
    <div className="flex items-center gap-0.5">
      {[1, 2, 3, 4, 5].map((i) => (
        <Star key={i} className={`h-4 w-4 ${i <= Math.round(rating) ? "fill-marker text-marker" : "text-ink/15"}`} />
      ))}
    </div>
  );
}

// نفس شكل ".highlight-mark" المستخدم في باقي صفحات المنصة (عنوان صفحة تسجيل الدخول،
// الشروط، إلخ) - بس النسخة دي بترسم نفسها زي ضربة قلم تظليل حقيقية بدل ما تظهر جاهزة، لأنها
// أول حاجة "حية" الزائر بيشوفها في الصفحة. مش بنلمس .highlight-mark::after الأصلية (بتفضل
// ثابتة في باقي الصفحات) عشان الحركة دي تفضل محصورة في لحظة الهيرو بس.
function HeroHighlightWord({ children }: { children: React.ReactNode }) {
  const { language } = useLanguage();
  const isRtl = language === "ar";
  const shouldReduceMotion = useReducedMotion();

  return (
    <span className="relative z-0 inline-block">
      <motion.span
        aria-hidden="true"
        className="absolute -z-10"
        style={{
          insetInlineStart: "-0.15em",
          insetInlineEnd: "-0.15em",
          bottom: "0.05em",
          height: "0.34em",
          background: "var(--color-marker)",
          opacity: 0.55,
          borderRadius: "2px 6px 3px 7px / 4px 2px 5px 3px",
          rotate: -0.6,
          transformOrigin: isRtl ? "right center" : "left center",
        }}
        initial={{ scaleX: 0 }}
        animate={{ scaleX: 1 }}
        transition={
          shouldReduceMotion
            ? { duration: 0.01 }
            : { duration: 0.7, delay: 0.65, ease: [0.65, 0, 0.35, 1] }
        }
      />
      {children}
    </span>
  );
}

// معاينة بصرية لكارت درس - عنصر التوقيع البصري في الهيرو، مش صورة استوك ولا شكل عام: بتحاكي
// نفس منطق كروت الكورسات الحقيقية في المنصة (badge المرحلة، اسم المدرس، التقييم) عشان الزائر
// يشوف من أول ثانية شكل المنتج الفعلي، مش وعد تسويقي مجرد.
// كل الحركات هنا مبنية على مكتبة motion (transform/opacity بس، compositor-only)، وبتحترم
// إعداد "تقليل الحركة" عن طريق useReducedMotion - لو مفعّل بنوقف التعويم المستمر ونخلي
// الدخول فوري تقريبًا، عشان مكتبة motion بتستخدم Web Animations API مباشرة ومش بتتأثر
// بقاعدة prefers-reduced-motion العامة في index.css (اللي بتتحكم بس في CSS transitions/animations).
function HeroLessonMockup() {
  const { t } = useTranslation();
  const { language } = useLanguage();
  const isRtl = language === "ar";
  const shouldReduceMotion = useReducedMotion();

  const floatTransition = shouldReduceMotion
    ? { duration: 0.01 }
    : { duration: 4.5, repeat: Infinity, ease: "easeInOut" as const };
  const badgeFloatTransition = shouldReduceMotion
    ? { duration: 0.01 }
    : { duration: 3.6, repeat: Infinity, ease: "easeInOut" as const, delay: 0.4 };

  return (
    <div className="relative mx-auto w-full max-w-sm select-none py-4" aria-hidden="true">
      <motion.div
        animate={shouldReduceMotion ? undefined : { y: [0, -8, 0] }}
        transition={floatTransition}
      >
        {/* كارت خلفي مائل - بيوحي بوجود مكتبة دروس كاملة ورا الكارت الأساسي، بيدخل بحركة بسيطة
            قبل الكارت الأساسي عشان يدّي إحساس "تكديس" الكروت فوق بعض */}
        <motion.div
          className="absolute inset-x-6 top-6 h-56 rounded-2xl bg-paper/10 ring-1 ring-paper/10"
          initial={{ opacity: 0, y: 10, rotate: 0 }}
          animate={{ opacity: 1, y: 0, rotate: 6 }}
          transition={{ duration: 0.6, delay: shouldReduceMotion ? 0 : 0.08, ease: [0.16, 1, 0.3, 1] }}
        />
        <motion.div
          className="absolute inset-x-3 top-3 h-56 rounded-2xl bg-paper/15 ring-1 ring-paper/10"
          initial={{ opacity: 0, y: 10, rotate: 0 }}
          animate={{ opacity: 1, y: 0, rotate: -3 }}
          transition={{ duration: 0.6, delay: shouldReduceMotion ? 0 : 0.18, ease: [0.16, 1, 0.3, 1] }}
        />

        {/* الكارت الأساسي */}
        <motion.div
          className="relative overflow-hidden rounded-2xl bg-surface shadow-xl shadow-ink/20 ring-1 ring-ink/5"
          initial={{ opacity: 0, y: 18, scale: 0.97 }}
          animate={{ opacity: 1, y: 0, scale: 1 }}
          transition={{ duration: 0.6, delay: shouldReduceMotion ? 0 : 0.26, ease: [0.16, 1, 0.3, 1] }}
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
              <motion.div
                className="h-full w-2/3 rounded-full bg-pine"
                style={{ transformOrigin: isRtl ? "right center" : "left center" }}
                initial={{ scaleX: 0 }}
                animate={{ scaleX: 1 }}
                transition={{ duration: 1, delay: shouldReduceMotion ? 0 : 0.7, ease: [0.16, 1, 0.3, 1] }}
              />
            </div>
            <p className="mt-1.5 text-xs text-slate">{t("home.heroMockup.progressLabel")}</p>
          </div>
        </motion.div>
      </motion.div>

      {/* شارة عائمة صغيرة بتلمّح لباقي المزايا (معاينة مجانية) من غير ما تتصادم بصريًا مع الكارت
          الأساسي - بتتعوّم بإيقاع مختلف شوية عن الكارت (تايمنج وdelay مختلفين) عشان تدّي إحساس
          عمق/parallax خفيف بدل ما تتحرك مع الكارت بالظبط زي حاجة واحدة صلدة */}
      <motion.div
        className="absolute -bottom-2 -start-4 flex items-center gap-1.5 rounded-full bg-marker px-3 py-1.5 text-xs font-bold text-ink-solid shadow-lg"
        initial={{ opacity: 0, scale: 0.6 }}
        animate={
          shouldReduceMotion
            ? { opacity: 1, scale: 1 }
            : { opacity: 1, scale: 1, y: [0, -5, 0], rotate: [0, -1.5, 0] }
        }
        transition={
          shouldReduceMotion
            ? { duration: 0.01 }
            : {
                opacity: { duration: 0.5, delay: 0.55, ease: [0.34, 1.56, 0.64, 1] },
                scale: { duration: 0.5, delay: 0.55, ease: [0.34, 1.56, 0.64, 1] },
                y: badgeFloatTransition,
                rotate: badgeFloatTransition,
              }
        }
      >
        <StarRating rating={5} />
      </motion.div>
    </div>
  );
}

// حركة دخول متتابعة (stagger) لعناصر نص الهيرو - كل عنصر بيظهر شوية بعد اللي قبله بدل
// ما يطلعوا كلهم فجأة مرة واحدة
const heroContainerVariants: Variants = {
  hidden: {},
  visible: { transition: { staggerChildren: 0.09, delayChildren: 0.02 } },
};

const heroItemVariants: Variants = {
  hidden: { opacity: 0, y: 14 },
  visible: { opacity: 1, y: 0, transition: { duration: 0.6, ease: [0.16, 1, 0.3, 1] } },
};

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

  return (
    <div>
      <Seo title={t("home.heroTitle1")} description={t("home.heroSubtitle")} />
      {/* Hero */}
      <section className="relative overflow-hidden bg-ink px-6 py-20 text-paper sm:py-24">
        {/* لمسة نسيج خفيفة في خلفية الهيرو بس (شعاعين باهتين من لون المارِكر) - بيتحركوا ببطء
            شديد عن طريق motion (transform بس)، تكسر رتابة اللون الغامق الصلد من غير ما تنافس
            النص أو تحتاج صورة خارجية */}
        <motion.div
          className="pointer-events-none absolute inset-0 opacity-[0.15]"
          style={{ background: "radial-gradient(ellipse 600px 400px at 15% 20%, var(--color-marker), transparent)" }}
          animate={shouldReduceMotion ? undefined : { x: ["0%", "3%", "0%"], y: ["0%", "4%", "0%"], scale: [1, 1.08, 1] }}
          transition={{ duration: 14, repeat: Infinity, ease: "easeInOut" }}
        />
        <motion.div
          className="pointer-events-none absolute inset-0 opacity-[0.15]"
          style={{ background: "radial-gradient(ellipse 500px 350px at 85% 80%, var(--color-pine), transparent)" }}
          animate={shouldReduceMotion ? undefined : { x: ["0%", "-4%", "0%"], y: ["0%", "-3%", "0%"], scale: [1, 1.1, 1] }}
          transition={{ duration: 16, repeat: Infinity, ease: "easeInOut" }}
        />
        <motion.div
          className="relative mx-auto grid max-w-6xl items-center gap-12 lg:grid-cols-[1.1fr_0.9fr]"
          initial="hidden"
          animate="visible"
          variants={shouldReduceMotion ? undefined : heroContainerVariants}
        >
          <div className="text-center lg:text-start">
            <motion.span
              className="mb-5 inline-flex items-center gap-1.5 rounded-full bg-paper/10 px-3.5 py-1.5 text-xs font-bold text-paper/90 ring-1 ring-paper/15"
              variants={shouldReduceMotion ? undefined : heroItemVariants}
            >
              <GraduationCap className="h-3.5 w-3.5 text-marker" />
              {t("home.heroEyebrow")}
            </motion.span>
            <motion.h1
              className="font-display text-4xl font-black leading-tight sm:text-5xl"
              variants={shouldReduceMotion ? undefined : heroItemVariants}
            >
              {t("home.heroTitle1")}
              <br />
              <HeroHighlightWord>
                <span className="text-marker">{t("home.heroTitle2")}</span>
              </HeroHighlightWord>
            </motion.h1>
            <motion.p
              className="mx-auto mt-6 max-w-xl text-lg text-paper/80 lg:mx-0"
              variants={shouldReduceMotion ? undefined : heroItemVariants}
            >
              {t("home.heroSubtitle")}
            </motion.p>

            <motion.div
              className="mt-8 flex flex-col items-center gap-3 sm:flex-row sm:justify-center lg:justify-start"
              variants={shouldReduceMotion ? undefined : heroItemVariants}
            >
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
            </motion.div>

            <motion.p
              className="mt-6 text-sm text-paper/60"
              variants={shouldReduceMotion ? undefined : heroItemVariants}
            >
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
            </motion.p>
          </div>

          <HeroLessonMockup />
        </motion.div>
      </section>

      <PlatformStatsStrip />

      <AdsBanner />

      {/* How it works */}
      <Reveal className="mx-auto max-w-6xl px-6 py-16">
        <div className="mx-auto max-w-2xl text-center">
          <h2 className="font-display text-2xl font-extrabold text-ink">{t("home.howItWorksTitle")}</h2>
          <p className="mt-2 text-slate">{t("home.howItWorksSubtitle")}</p>
        </div>
        <div className="mt-10 grid grid-cols-1 gap-6 sm:grid-cols-3">
          {howItWorksSteps.map((step, i) => (
            <div key={i} className="relative text-center sm:text-start">
              <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl bg-marker/15 text-marker-dark sm:mx-0">
                <step.icon className="h-6 w-6" />
              </div>
              <p className="mt-4 font-display text-lg font-bold text-ink">
                <span className="me-1.5 text-marker-dark">{i + 1}.</span>
                {step.title}
              </p>
              <p className="mt-1.5 text-sm leading-relaxed text-slate">{step.desc}</p>
            </div>
          ))}
        </div>
      </Reveal>

      {/* Featured Courses - "الأكثر طلبًا" مرتبة بعدد الاشتراكات الفعلي من الباك اند، مش قايمة
          يدوية أو ترتيب عشوائي - بتدّي الزائر لمحة عن أفضل محتوى قبل ما يدخل في الفلاتر */}
      {featuredCourses.length > 0 && (
        <Reveal className="bg-paper-dim/40 px-6 py-16">
          <div className="mx-auto max-w-6xl">
            <div className="mb-8 flex items-center justify-center gap-2">
              <Flame className="h-6 w-6 text-clay" />
              <h2 className="font-display text-2xl font-extrabold text-ink">{t("home.featuredCourses")}</h2>
            </div>
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
              {featuredCourses.map((course) => (
                <CourseCard key={course.id} course={course} />
              ))}
            </div>
          </div>
        </Reveal>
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
            {courses.map((course) => (
              <CourseCard key={course.id} course={course} />
            ))}
          </div>
        )}
      </section>

      {/* Featured Teachers */}
      {teachers.length > 0 && (
        <Reveal className="bg-paper-dim/40 px-6 py-16">
          <div className="mx-auto max-w-6xl">
            <h2 className="mb-8 text-center font-display text-2xl font-extrabold text-ink">{t("home.featuredTeachers")}</h2>
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
              {teachers.map((tItem) => (
                <Link key={tItem.teacherId} to={`/teachers/${tItem.teacherId}`}>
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
              ))}
            </div>
          </div>
        </Reveal>
      )}

      {/* Reviews */}
      {reviews.length > 0 && (
        <Reveal className="px-6 py-16">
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
        </Reveal>
      )}

      {/* Pricing */}
      {plans.length > 0 && (
        <Reveal className="bg-paper-dim/40 px-6 py-16">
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
        </Reveal>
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

      {/* Closing CTA - نفس لون الهيرو (ink) عشان تبقى نهاية الصفحة "bookend" بصري لبدايتها،
          ودعوة أخيرة للتسجيل بعد ما الزائر شاف المواد والمدرسين والتقييمات والأسعار */}
      <section className="bg-ink px-6 py-16 text-center text-paper">
        <h2 className="font-display text-2xl font-extrabold sm:text-3xl">{t("home.closingCtaTitle")}</h2>
        <p className="mx-auto mt-2 max-w-md text-paper/75">{t("home.closingCtaSubtitle")}</p>
        <Link to="/register" className="mt-6 inline-block">
          <Button variant="secondary" size="lg">
            {t("home.closingCtaButton")}
          </Button>
        </Link>
      </section>
    </div>
  );
}
