import { type ReactNode } from "react";
import { motion, useReducedMotion } from "motion/react";
import clsx from "clsx";

interface RevealProps {
  children: ReactNode;
  className?: string;
  /** تأخير بسيط بالمللي ثانية - مفيد لعمل تتابع (stagger) بين كذا عنصر بيظهروا في نفس الوقت
      تقريبًا (زي كروت شبكة)، كل واحد بتأخير أكبر شوية من اللي قبله */
  delayMs?: number;
  /**
   * 'up': ظهور + طلوع لفوق بسيط (2D) - الافتراضي، مناسب للعناوين والنصوص.
   * 'tilt': دخول ثلاثي الأبعاد بميل حوالين محور X + تكبير خفيف (perspective) - مناسب لكروت
   *         الشبكات (كورسات، مدرّسين، تقييمات، خطط اشتراك) عشان تدّي إحساس "عمق" حقيقي بدل
   *         الحركة المسطّحة العادية.
   */
  variant?: "up" | "tilt";
}

const variants = {
  up: {
    hidden: { opacity: 0, y: 28 },
    shown: { opacity: 1, y: 0 },
  },
  tilt: {
    hidden: { opacity: 0, y: 46, rotateX: -18, scale: 0.94 },
    shown: { opacity: 1, y: 0, rotateX: 0, scale: 1 },
  },
};

/**
 * بيلف أي قسم/عنصر ويظهّره بحركة احترافية أول مرة يوصله السكرول، بدل ما يظهر فجأة. مبني على
 * مكتبة motion (Framer Motion) - بيستخدم whileInView مع viewport.once عشان الحركة تتنفّذ مرة
 * واحدة بس لكل عنصر (مش كل مرة يدخل ويخرج من الشاشة، ده كان بيبقى مزعج في صفحة طويلة).
 * بيحترم تلقائيًا إعداد "تقليل الحركة" (prefers-reduced-motion) عن طريق useReducedMotion، فلو
 * المستخدم مفعّله بيتقفل الـ transform/3D تمامًا ويفضل بس فيد بسيط جدًا.
 */
export function Reveal({ children, className, delayMs = 0, variant = "up" }: RevealProps) {
  const shouldReduceMotion = useReducedMotion();
  const v = variants[variant];

  if (shouldReduceMotion) {
    return <div className={className}>{children}</div>;
  }

  return (
    <motion.div
      initial="hidden"
      whileInView="shown"
      viewport={{ once: true, amount: 0.2, margin: "-60px" }}
      variants={v}
      transition={{ duration: 0.7, delay: delayMs / 1000, ease: [0.16, 1, 0.3, 1] }}
      style={variant === "tilt" ? { transformPerspective: 1200 } : undefined}
      className={clsx(className)}
    >
      {children}
    </motion.div>
  );
}
