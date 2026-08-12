import { type InputHTMLAttributes, forwardRef } from "react";
import clsx from "clsx";

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  label?: string;
  error?: string;
}

export const Input = forwardRef<HTMLInputElement, InputProps>(
  ({ label, error, className, id, ...props }, ref) => {
    const inputId = id ?? props.name;
    return (
      <div className="flex flex-col gap-1.5">
        {label && (
          <label htmlFor={inputId} className="text-sm font-bold text-ink">
            {label}
          </label>
        )}
        <input
          ref={ref}
          id={inputId}
          className={clsx(
            "rounded-lg border bg-surface px-4 py-2.5 text-ink placeholder:text-slate/60",
            "focus:outline-none focus:ring-2 focus:ring-marker/60 focus:border-marker",
            error ? "border-clay" : "border-ink/15",
            className
          )}
          {...props}
        />
        {error && <span className="text-sm text-clay">{error}</span>}
      </div>
    );
  }
);
Input.displayName = "Input";
