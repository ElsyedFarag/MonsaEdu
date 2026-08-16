import { useCallback, useSyncExternalStore } from "react";
import { wishlistStore } from "./wishlistStore";

// بياخد courseId ويرجّع حالته هو بس - عكس التصميم القديم اللي كان بيرجّع دالة عامة
// isWishlisted(id) من Context مشترك. الفرق الجوهري: useSyncExternalStore هنا بيشترك في
// getSnapshot الخاص بالكارت ده بس (wishlistStore.has(courseId))، فـ React بيقارن الناتج القديم
// بالجديد لكل مشترك على حدة، ومش بيعيد رندر إلا اللي القيمة بتاعته اتغيّرت فعلًا - راجع
// wishlistStore.ts لشرح كامل للمشكلة اللي كانت موجودة وسبب الحل ده.
export function useWishlist(courseId: number) {
  const isWishlisted = useSyncExternalStore(wishlistStore.subscribe, () => wishlistStore.has(courseId));

  const toggle = useCallback(() => wishlistStore.toggle(courseId), [courseId]);

  return { isWishlisted, toggle };
}
