import { addToWishlist, removeFromWishlist } from "../api/wishlist";

// السبب الحقيقي وراء التقطع اللي كان حاصل في شبكة كروت الكورسات: التصميم القديم كان بيحط
// isWishlisted/toggle في React Context واحد مشترك بين كل الكروت. أي تغيير في مفضلة أي كارت
// (حتى لو كارت واحد بس) كان بيغيّر الـ Context value كله، وده بيخلي React يعيد رندر *كل* الكروت
// الظاهرة على الصفحة (ممكن تكون 20-30 كارت)، مش الكارت اللي فعلًا اتغيّر - ده اللي كان بيحس
// المستخدم إنه "تقطع" أو "بطء" وقت التفاعل مع الصفحة.
//
// الحل هنا: Store خارجي بسيط (Singleton، برا React) بيستخدم useSyncExternalStore مع Selector
// لكل كارت لوحده (راجع useWishlist.ts). كل كارت بيشترك في حالته هو بس (ids.has(courseId))،
// فلما ids تتغيّر، React بيعيد حساب الـ Selector لكل مشترك لكن بيعيد الرندر فعليًا بس للمشتركين
// اللي القيمة المُرجعة بتاعتهم اتغيّرت فعلًا - يعني الكارت اللي اتدوس عليه بس.
type Listener = () => void;

let ids: ReadonlySet<number> = new Set();
const listeners = new Set<Listener>();

function notify() {
  listeners.forEach((listener) => listener());
}

export const wishlistStore = {
  subscribe(listener: Listener) {
    listeners.add(listener);
    return () => listeners.delete(listener);
  },

  has(courseId: number) {
    return ids.has(courseId);
  },

  // بيستبدل المجموعة كلها (وقت أول تحميل، أو تسجيل دخول/خروج) - راجع WishlistContext.tsx
  setIds(next: Set<number>) {
    ids = next;
    notify();
  },

  async toggle(courseId: number) {
    const wasWishlisted = ids.has(courseId);

    // تحديث محلي فوري (Optimistic) عشان الأيقونة تستجيب على طول من غير استنى رد السيرفر
    const optimistic = new Set(ids);
    if (wasWishlisted) optimistic.delete(courseId);
    else optimistic.add(courseId);
    ids = optimistic;
    notify();

    try {
      if (wasWishlisted) await removeFromWishlist(courseId);
      else await addToWishlist(courseId);
    } catch {
      // فشل الطلب - نرجّع الحالة القديمة تاني
      const reverted = new Set(ids);
      if (wasWishlisted) reverted.add(courseId);
      else reverted.delete(courseId);
      ids = reverted;
      notify();
    }
  },
};
