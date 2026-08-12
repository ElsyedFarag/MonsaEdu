import { type SelectHTMLAttributes, forwardRef } from "react";
import clsx from "clsx";

interface SelectProps extends SelectHTMLAttributes<HTMLSelectElement> {
  label?: string;
  error?: string;
}

export const Select = forwardRef<HTMLSelectElement, SelectProps>(
  ({ label, error, className, id, children, ...props }, ref) => {
    const selectId = id ?? props.name;
    return (
      <div className="flex flex-col gap-1.5">
        {label && (
          <label htmlFor={selectId} className="text-sm font-bold text-ink">
            {label}
          </label>
        )}
        <select
          ref={ref}
          id={selectId}
          className={clsx(
            "rounded-lg border bg-surface px-4 py-2.5 text-ink",
            "focus:outline-none focus:ring-2 focus:ring-marker/60 focus:border-marker",
            error ? "border-clay" : "border-ink/15",
            className
          )}
          {...props}
        >
          {children}
        </select>
        {error && <span className="text-sm text-clay">{error}</span>}
      </div>
    );
  }
);
Select.displayName = "Select";
