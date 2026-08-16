import { useEffect, useState } from "react";

/**
 * بيرجّع true بمجرد ما المستخدم يعمل سكرول لتحت مسافة أكبر من threshold. بنستخدم
 * { passive: true } على الـ scroll listener عشان المتصفح يعرف من الأول إننا مش هنعمل
 * preventDefault، فيقدر يكمّل التمرير بسلاسة من غير ما ينتظر الـ handler بتاعنا يخلص.
 */
export function useScrolled(threshold = 8) {
  const [isScrolled, setIsScrolled] = useState(false);

  useEffect(() => {
    function handleScroll() {
      setIsScrolled(window.scrollY > threshold);
    }
    handleScroll();
    window.addEventListener("scroll", handleScroll, { passive: true });
    return () => window.removeEventListener("scroll", handleScroll);
  }, [threshold]);

  return isScrolled;
}
