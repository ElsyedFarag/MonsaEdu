import { useEffect, useRef, useState } from "react";

/**
 * بيرجّع ref تحطّه على أي عنصر، وbiرجع true أول ما العنصر يظهر جزء منه في الشاشة أثناء التمرير.
 * بمجرد ما يظهر مرة واحدة بنسيب الـ observer (once: true افتراضيًا) - عشان الحركة تحصل مرة واحدة
 * بس أول ما القسم يظهر، مش كل مرة المستخدم يعمل سكرول لفوق وتحت تاني (ده كان هيبقى مزعج ومشتت).
 */
export function useInView<T extends HTMLElement>(options?: { threshold?: number; once?: boolean }) {
  const ref = useRef<T>(null);
  const [isInView, setIsInView] = useState(false);
  const { threshold = 0.15, once = true } = options ?? {};

  useEffect(() => {
    const node = ref.current;
    if (!node) return;

    // بيئات مفيهاش IntersectionObserver (متصفحات قديمة جدًا، أو بيئة اختبار زي jsdom) -
    // بنخلي المحتوى ظاهر على طول بدل ما يفضل مخفي للأبد؛ الحركة نفسها كماليّة، مش المحتوى
    if (typeof IntersectionObserver === "undefined") {
      setIsInView(true);
      return;
    }

    const observer = new IntersectionObserver(
      ([entry]) => {
        if (entry.isIntersecting) {
          setIsInView(true);
          if (once) observer.disconnect();
        } else if (!once) {
          setIsInView(false);
        }
      },
      { threshold }
    );

    observer.observe(node);
    return () => observer.disconnect();
  }, [threshold, once]);

  return { ref, isInView };
}
