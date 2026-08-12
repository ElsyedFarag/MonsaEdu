import { createContext, useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import { addToWishlist, fetchMyWishlistIds, removeFromWishlist } from "../api/wishlist";
import { useAuth } from "../auth/useAuth";

interface WishlistContextValue {
  isWishlisted: (courseId: number) => boolean;
  toggle: (courseId: number) => Promise<void>;
}

// eslint-disable-next-line react-refresh/only-export-components
export const WishlistContext = createContext<WishlistContextValue | null>(null);

export function WishlistProvider({ children }: { children: ReactNode }) {
  const { user } = useAuth();
  const isStudent = !!user?.roles.includes("Student");
  const [ids, setIds] = useState<Set<number>>(new Set());

  // بنجيب معرّفات مفضلة الطالب مرة واحدة بس (مش لكل صفحة/كارت بيظهر فيها) وقت ما يبقى مسجّل
  // دخول كطالب، ونحتفظ بيها في الذاكرة - أي إضافة/إزالة بعد كده بتتحدّث محليًا (Optimistic) من غير
  // ما نعيد الجلب من السيرفر تاني
  useEffect(() => {
    if (!isStudent) {
      setIds(new Set());
      return;
    }
    fetchMyWishlistIds()
      .then((data) => setIds(new Set(data)))
      .catch(() => setIds(new Set()));
  }, [isStudent]);

  const isWishlisted = useCallback((courseId: number) => ids.has(courseId), [ids]);

  const toggle = useCallback(
    async (courseId: number) => {
      if (!isStudent) return;
      const currentlyWishlisted = ids.has(courseId);

      // تحديث الحالة محليًا فورًا (Optimistic) عشان الأيقونة تستجيب على طول من غير ما تستنى رد
      // السيرفر، وبعدين نبعت الطلب الفعلي؛ لو فشل، نرجّع الحالة القديمة تاني
      setIds((prev) => {
        const next = new Set(prev);
        if (currentlyWishlisted) next.delete(courseId);
        else next.add(courseId);
        return next;
      });

      try {
        if (currentlyWishlisted) await removeFromWishlist(courseId);
        else await addToWishlist(courseId);
      } catch {
        setIds((prev) => {
          const next = new Set(prev);
          if (currentlyWishlisted) next.add(courseId);
          else next.delete(courseId);
          return next;
        });
      }
    },
    [ids, isStudent]
  );

  // ملحوظة معمارية: isWishlisted/toggle بيتغيّروا (كـ reference) في كل مرة ids تتغيّر - يعني
  // بما إن كل كروت الكورسات بتقرا من نفس الـ Context ده، الدوسة على قلب في كارت واحد بتخلي كل
  // الكروت الظاهرة تعيد الـ render (مش بس اللي اتدوس عليه) لأنها كلها مشتركة في نفس الـ isWishlisted.
  // الـ useMemo هنا بيمنع إعادة إنشاء الـ object من غير داعي لما deps مش اتغيّرت أصلًا، لكن
  // التصميم الأساسي (دالة واحدة مشتركة بدل حالة لكل كارت) هو سبب إعادة الرندر وقت التبديل الفعلي
  const value = useMemo<WishlistContextValue>(() => ({ isWishlisted, toggle }), [isWishlisted, toggle]);

  return <WishlistContext.Provider value={value}>{children}</WishlistContext.Provider>;
}
