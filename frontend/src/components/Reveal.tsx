import { type ReactNode } from "react";
import clsx from "clsx";
import { useInView } from "../lib/hooks/useInView";

interface RevealProps {
  children: ReactNode;
  className?: string;
  /** تأخير بسيط بالمللي ثانية - مفيد لما تكون عندك كذا Reveal جنب بعض وعايز يظهروا بالتتابع */
  delayMs?: number;
}

/**
 * بيلف أي قسم ويظهّره بحركة "ظهور + طلوع لفوق" بسيطة أول مرة يوصله السكرول - بدل ما القسم يظهر
 * فجأة، ده بيدّي إحساس أكثر احترافية للصفحة من غير ما يبقى ملفت للنظر أو متكرر بشكل مزعج.
 * محترم تلقائيًا لإعداد "تقليل الحركة" (prefers-reduced-motion) لأن transition-duration بيتصفّر
 * عالميًا في index.css لأي مستخدم مفعّل الإعداد ده.
 */
export function Reveal({ children, className, delayMs = 0 }: RevealProps) {
  const { ref, isInView } = useInView<HTMLDivElement>();

  return (
    <div
      ref={ref}
      style={delayMs ? { transitionDelay: `${delayMs}ms` } : undefined}
      className={clsx(
        "transition-all duration-700 ease-out",
        isInView ? "opacity-100 translate-y-0" : "opacity-0 translate-y-6",
        className
      )}
    >
      {children}
    </div>
  );
}
