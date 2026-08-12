interface BarItem {
  label: string;
  value: number;
  sublabel?: string;
}

// شريط أفقي بسيط لكل عنصر (مادة/موضوع) بيوضّح نسبة الأداء - بدون أي مكتبة خارجية. اللون
// بيتغيّر حسب مستوى الأداء (أحمر للضعيف، أصفر للمتوسط، أخضر للجيد) عشان يبرز نقاط الضعف بصريًا
export function WeaknessBarList({ items }: { items: BarItem[] }) {
  if (items.length === 0) return null;

  const colorFor = (value: number) => {
    if (value < 50) return "var(--color-clay)";
    if (value < 75) return "var(--color-marker)";
    return "var(--color-pine)";
  };

  return (
    <div className="flex flex-col gap-3">
      {items.map((item, i) => (
        <div key={i}>
          <div className="mb-1 flex items-center justify-between text-sm">
            <span className="font-bold text-ink">{item.label}</span>
            <span className="text-slate">
              {item.value}% {item.sublabel ? `· ${item.sublabel}` : ""}
            </span>
          </div>
          <div className="h-2.5 w-full overflow-hidden rounded-full bg-ink/5">
            <div
              className="h-full rounded-full transition-all"
              style={{ width: `${Math.max(2, Math.min(100, item.value))}%`, backgroundColor: colorFor(item.value) }}
            />
          </div>
        </div>
      ))}
    </div>
  );
}
