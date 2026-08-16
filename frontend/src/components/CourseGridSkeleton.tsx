import { Card } from "./ui/Card";

// بيقلّد أبعاد وتخطيط CourseCard الحقيقي بالظبط (نفس ارتفاع الصورة، نفس المسافات) - عشان لما
// البيانات توصل، الكروت الحقيقية تحل محل الـ skeleton من غير ما الصفحة "تقفز" أو يتغيّر ارتفاعها
// فجأة (Layout Shift)، وعشان الإحساس بالتحميل يكون أسرع وأكثر احترافية من سبينر واحد في النص
function CourseCardSkeleton() {
  return (
    <Card className="h-full overflow-hidden">
      <div className="h-36 w-full animate-pulse bg-ink/10" />
      <div className="p-4">
        <div className="h-3 w-16 animate-pulse rounded bg-ink/10" />
        <div className="mt-2 h-5 w-4/5 animate-pulse rounded bg-ink/10" />
        <div className="mt-2 h-5 w-2/5 animate-pulse rounded bg-ink/10" />
        <div className="mt-4 flex items-center justify-between border-t border-ink/10 pt-3">
          <div className="h-4 w-24 animate-pulse rounded bg-ink/10" />
          <div className="h-4 w-14 animate-pulse rounded bg-ink/10" />
        </div>
      </div>
    </Card>
  );
}

export function CourseGridSkeleton({ count = 6 }: { count?: number }) {
  return (
    <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3" aria-hidden="true">
      {Array.from({ length: count }, (_, i) => (
        <CourseCardSkeleton key={i} />
      ))}
    </div>
  );
}
