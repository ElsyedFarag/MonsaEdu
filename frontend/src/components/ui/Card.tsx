import type { HTMLAttributes } from "react";
import clsx from "clsx";

export function Card({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return (
    <div
      className={clsx("bg-surface rounded-2xl border border-ink/10 shadow-sm", className)}
      {...props}
    />
  );
}
