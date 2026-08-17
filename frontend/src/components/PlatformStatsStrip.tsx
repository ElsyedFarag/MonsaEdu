import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { BookOpen, GraduationCap, Users } from "lucide-react";
import { fetchPlatformStats, type PlatformStats } from "../lib/api/home";
import { Reveal } from "./Reveal";

// أرقام آلاف مضغوطة (1.2K) بدل رقم كامل طويل (1200) - بس بأرقام لاتينية ثابتة (مش Intl compact
// اللي ممكن يحوّل لأرقام هندية-عربية في locale "ar")، عشان يفضل متوافق مع باقي أرقام المنصة
// (الأسعار مثلًا) اللي كلها بتتعرض بأرقام لاتينية عادية
function formatStatCount(value: number): string {
  if (value < 1000) return String(value);
  const thousands = value / 1000;
  return `${Number.isInteger(thousands) ? thousands : thousands.toFixed(1)}K+`;
}

export function PlatformStatsStrip() {
  const { t } = useTranslation();
  const [stats, setStats] = useState<PlatformStats | null>(null);

  useEffect(() => {
    // فشل جلب الإحصائيات مش لازم يعطّل باقي الصفحة الرئيسية - الشريط ببساطة بيختفي
    // (raise لأي خطأ في الكونسول بس للتشخيص، من غير ما يوقف رندر بقية الصفحة)
    fetchPlatformStats()
      .then(setStats)
      .catch(() => setStats(null));
  }, []);

  // بيانات حقيقية بس - لو لسه معندناش أي طالب/مدرس/مادة فعليًا (منصة جديدة أو الـ API لسه
  // مارجعش)، الأفضل نخفي الشريط كليًا بدل ما نعرض أصفار تدي انطباع سيء عن منصة "فاضية"
  if (!stats || stats.studentsCount + stats.teachersCount + stats.coursesCount === 0) return null;

  const items = [
    { icon: Users, value: stats.studentsCount, label: t("home.stats.students") },
    { icon: GraduationCap, value: stats.teachersCount, label: t("home.stats.teachers") },
    { icon: BookOpen, value: stats.coursesCount, label: t("home.stats.courses") },
  ];

  return (
    <div className="border-b border-ink/10 bg-surface px-6 py-8">
      <div className="mx-auto grid max-w-4xl grid-cols-3 gap-4">
        {items.map((item, i) => (
          <Reveal key={item.label} variant="tilt" delayMs={i * 100} className="flex flex-col items-center gap-1.5 text-center">
            <item.icon className="h-5 w-5 text-marker-dark" />
            <p className="font-display text-2xl font-black text-ink sm:text-3xl">{formatStatCount(item.value)}</p>
            <p className="text-xs font-bold text-slate sm:text-sm">{item.label}</p>
          </Reveal>
        ))}
      </div>
    </div>
  );
}
