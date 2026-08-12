import type { ReactNode } from "react";
import clsx from "clsx";

type Tone = "neutral" | "success" | "warning" | "danger";

const toneClasses: Record<Tone, string> = {
  neutral: "bg-ink/5 text-ink",
  success: "bg-pine-light text-pine",
  warning: "bg-marker/15 text-marker-dark",
  danger: "bg-clay-light text-clay",
};

export function Badge({ tone = "neutral", children }: { tone?: Tone; children: ReactNode }) {
  return (
    <span className={clsx("inline-flex items-center rounded-full px-3 py-1 text-xs font-bold", toneClasses[tone])}>
      {children}
    </span>
  );
}
