interface LinePoint {
  label: string;
  value: number;
}

// رسم بياني خطي بسيط بدون أي مكتبة خارجية (SVG خام) - كافي لعدد النقاط المتوقع لتقدم طالب
// واحد عبر الوقت. القيم متوقّعة كنسب مئوية من 0 لـ100
export function ProgressLineChart({ points, height = 220 }: { points: LinePoint[]; height?: number }) {
  if (points.length === 0) return null;

  const width = 640;
  const padding = { top: 16, bottom: 28, left: 8, right: 8 };
  const innerWidth = width - padding.left - padding.right;
  const innerHeight = height - padding.top - padding.bottom;

  const stepX = points.length > 1 ? innerWidth / (points.length - 1) : 0;
  const coords = points.map((p, i) => ({
    x: padding.left + (points.length > 1 ? i * stepX : innerWidth / 2),
    y: padding.top + innerHeight - (Math.max(0, Math.min(100, p.value)) / 100) * innerHeight,
    ...p,
  }));

  const linePath = coords.map((c, i) => `${i === 0 ? "M" : "L"} ${c.x} ${c.y}`).join(" ");
  const areaPath = `${linePath} L ${coords[coords.length - 1].x} ${padding.top + innerHeight} L ${coords[0].x} ${padding.top + innerHeight} Z`;

  const gridLines = [0, 25, 50, 75, 100];

  return (
    <svg viewBox={`0 0 ${width} ${height}`} className="w-full" preserveAspectRatio="none" role="img" aria-label="progress over time">
      {gridLines.map((g) => {
        const y = padding.top + innerHeight - (g / 100) * innerHeight;
        return (
          <g key={g}>
            <line x1={padding.left} y1={y} x2={width - padding.right} y2={y} stroke="var(--color-slate)" strokeOpacity={0.15} strokeWidth={1} />
            <text x={0} y={y + 4} fontSize={10} fill="var(--color-slate)">
              {g}%
            </text>
          </g>
        );
      })}

      <path d={areaPath} fill="var(--color-pine)" fillOpacity={0.1} />
      <path d={linePath} fill="none" stroke="var(--color-pine)" strokeWidth={2.5} strokeLinecap="round" strokeLinejoin="round" />

      {coords.map((c, i) => (
        <g key={i}>
          <circle cx={c.x} cy={c.y} r={4} fill="var(--color-pine)" />
          <title>
            {c.label}: {c.value}%
          </title>
        </g>
      ))}

      {coords.length > 1 &&
        coords
          .filter((_, i) => i === 0 || i === coords.length - 1 || i === Math.floor(coords.length / 2))
          .map((c, i) => (
            <text key={i} x={c.x} y={height - 6} fontSize={10} fill="var(--color-slate)" textAnchor="middle">
              {c.label}
            </text>
          ))}
    </svg>
  );
}
