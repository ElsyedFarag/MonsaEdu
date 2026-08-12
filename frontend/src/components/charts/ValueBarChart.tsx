interface BarPoint {
  label: string;
  value: number;
}

// شارت أعمدة SVG خام (زي ProgressLineChart بالظبط بدون مكتبة خارجية) لكن للقيم اللي مقياسها
// مش نسبة مئوية ثابتة من 0 لـ100 (زي الإيرادات اليومية) - بيحسب أعلى قيمة في البيانات نفسها
// ويبني عليها خطوط الشبكة، فبيشتغل مع أي مقياس أرقام تلقائيًا
export function ValueBarChart({
  points,
  height = 220,
  valueFormatter = (v: number) => String(v),
}: {
  points: BarPoint[];
  height?: number;
  valueFormatter?: (value: number) => string;
}) {
  if (points.length === 0) return null;

  const width = 640;
  const padding = { top: 16, bottom: 28, left: 8, right: 8 };
  const innerWidth = width - padding.left - padding.right;
  const innerHeight = height - padding.top - padding.bottom;

  const maxValue = Math.max(...points.map((p) => p.value), 1);
  const stepX = innerWidth / points.length;
  const barWidth = Math.max(stepX * 0.6, 1);

  const bars = points.map((p, i) => {
    const barHeight = (Math.max(0, p.value) / maxValue) * innerHeight;
    return {
      ...p,
      x: padding.left + i * stepX + (stepX - barWidth) / 2,
      y: padding.top + innerHeight - barHeight,
      barHeight,
    };
  });

  const gridFractions = [0, 0.25, 0.5, 0.75, 1];

  return (
    <svg viewBox={`0 0 ${width} ${height}`} className="w-full" preserveAspectRatio="none" role="img" aria-label="daily values">
      {gridFractions.map((f) => {
        const y = padding.top + innerHeight - f * innerHeight;
        return (
          <g key={f}>
            <line x1={padding.left} y1={y} x2={width - padding.right} y2={y} stroke="var(--color-slate)" strokeOpacity={0.15} strokeWidth={1} />
            <text x={0} y={y + 4} fontSize={9} fill="var(--color-slate)">
              {valueFormatter(Math.round(maxValue * f))}
            </text>
          </g>
        );
      })}

      {bars.map((b, i) => (
        <g key={i}>
          <rect x={b.x} y={b.y} width={barWidth} height={Math.max(b.barHeight, 1)} rx={2} fill="var(--color-marker)" />
          <title>
            {b.label}: {valueFormatter(b.value)}
          </title>
        </g>
      ))}

      {bars.length > 1 &&
        bars
          .filter((_, i) => i === 0 || i === bars.length - 1 || i === Math.floor(bars.length / 2))
          .map((b, i) => (
            <text key={i} x={b.x + barWidth / 2} y={height - 6} fontSize={10} fill="var(--color-slate)" textAnchor="middle">
              {b.label}
            </text>
          ))}
    </svg>
  );
}
