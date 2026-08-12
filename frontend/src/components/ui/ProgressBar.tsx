import clsx from "clsx";

// شريط تقدم بسيط بيلوّن نفسه أخضر (pine) لو اكتمل بالكامل، وإلا لون الماركر الافتراضي.
// بياخد نسبة من 0 لـ 100 ومش بيتعامل مع أي حسابات - كل الحساب بيحصل في الصفحة اللي بتستخدمه
export function ProgressBar({ percentage, className }: { percentage: number; className?: string }) {
  const clamped = Math.min(100, Math.max(0, percentage));
  return (
    <div className={clsx("h-2 w-full overflow-hidden rounded-full bg-ink/10", className)}>
      <div
        className={clsx("h-full rounded-full transition-[width]", clamped >= 100 ? "bg-pine" : "bg-marker")}
        style={{ width: `${clamped}%` }}
      />
    </div>
  );
}
