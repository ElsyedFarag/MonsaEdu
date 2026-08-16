import { type ReactNode } from "react";
import { motion, useReducedMotion } from "motion/react";

interface RevealProps {
  children: ReactNode;
  className?: string;
  /** تأخير بسيط بالثانية - مفيد لما تكون عندك كذا Reveal جنب بعض وعايز يظهروا بالتتابع */
  delayMs?: number;
}

/**
 * بيلف أي قسم ويظهّره بحركة "ظهور + طلوع لفوق" بسيطة أول مرة يوصله السكرول - بدل ما القسم يظهر
 * فجأة، ده بيدّي إحساس أكثر احترافية للصفحة من غير ما يبقى ملفت للنظر أو متكرر بشكل مزعج.
 * مبني على مكتبة motion (whileInView) بدل IntersectionObserver يدوي - نفس المكتبة المستخدمة
 * في حركات الهيرو، فكل حركات الموقع بتتحكم من مصدر واحد. "once: true" (viewport.once) يعني
 * الحركة بتحصل مرة واحدة بس أول ما القسم يظهر، مش كل مرة المستخدم يعمل سكرول لفوق وتحت تاني.
 * useReducedMotion بيتأكد إن المستخدمين اللي مفعّلين "تقليل الحركة" ياخدوا المحتوى فورًا من
 * غير أي حركة (Web Animations API بتاعة motion مش متأثرة بقاعدة الـ CSS العامة في index.css).
 */
export function Reveal({ children, className, delayMs = 0 }: RevealProps) {
  const shouldReduceMotion = useReducedMotion();

  return (
    <motion.div
      initial={{ opacity: 0, y: 24 }}
      whileInView={{ opacity: 1, y: 0 }}
      viewport={{ once: true, amount: 0.15 }}
      transition={
        shouldReduceMotion
          ? { duration: 0.01 }
          : { duration: 0.7, delay: delayMs / 1000, ease: [0.16, 1, 0.3, 1] }
      }
      className={className}
    >
      {children}
    </motion.div>
  );
}
