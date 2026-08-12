import { type TextareaHTMLAttributes, forwardRef } from "react";
import clsx from "clsx";

interface TextareaProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  label?: string;
  error?: string;
}

export const Textarea = forwardRef<HTMLTextAreaElement, TextareaProps>(
  ({ label, error, className, id, ...props }, ref) => {
    const textareaId = id ?? props.name;
    return (
      <div className="flex flex-col gap-1.5">
        {label && (
          <label htmlFor={textareaId} className="text-sm font-bold text-ink">
            {label}
          </label>
        )}
        <textarea
          ref={ref}
          id={textareaId}
          className={clsx(
            "min-h-24 rounded-lg border bg-surface px-4 py-2.5 text-ink placeholder:text-slate/60",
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
Textarea.displayName = "Textarea";
