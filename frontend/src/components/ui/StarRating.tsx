import { useState } from "react";
import { Star } from "lucide-react";

interface StarRatingProps {
  value: number;
  onChange?: (value: number) => void;
  size?: number;
}

// لو onChange موجود بيبقى تفاعلي (لاختيار التقييم)، لو مش موجود بيبقى للعرض بس
export function StarRating({ value, onChange, size = 18 }: StarRatingProps) {
  const [hovered, setHovered] = useState<number | null>(null);
  const isInteractive = Boolean(onChange);
  const displayValue = hovered ?? value;

  return (
    <div className="flex items-center gap-0.5" role={isInteractive ? "radiogroup" : undefined} aria-label="التقييم">
      {[1, 2, 3, 4, 5].map((star) => {
        const starIcon = (
          <Star
            style={{ width: size, height: size }}
            className={star <= displayValue ? "fill-marker text-marker" : "fill-transparent text-ink/25"}
          />
        );

        if (!isInteractive) {
          return (
            <span key={star} aria-hidden="true">
              {starIcon}
            </span>
          );
        }

        return (
          <button
            key={star}
            type="button"
            onClick={() => onChange?.(star)}
            onMouseEnter={() => setHovered(star)}
            onMouseLeave={() => setHovered(null)}
            className="cursor-pointer"
            aria-label={`${star} من 5 نجوم`}
          >
            {starIcon}
          </button>
        );
      })}
    </div>
  );
}
