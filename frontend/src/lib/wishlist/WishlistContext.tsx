import { useEffect, type ReactNode } from "react";
import { fetchMyWishlistIds } from "../api/wishlist";
import { useAuth } from "../auth/useAuth";
import { wishlistStore } from "./wishlistStore";

// اسم المكوّن اتسيب "WishlistProvider" (بدل ما يتغيّر لـ WishlistSync مثلًا) عشان يفضل نفس شكل
// الاستخدام في App.tsx (بيلف children) من غير أي تعديل هناك - لكنه دلوقتي مش بيوفّر React Context
// فعليًا؛ هو بس بيزامن بيانات المصادقة مع الـ Store الخارجي (راجع wishlistStore.ts للسبب الكامل)
export function WishlistProvider({ children }: { children: ReactNode }) {
  const { user } = useAuth();
  const isStudent = !!user?.roles.includes("Student");

  // بنجيب معرّفات مفضلة الطالب مرة واحدة بس (مش لكل صفحة/كارت بيظهر فيها) وقت ما يبقى مسجّل
  // دخول كطالب، ونحتفظ بيها في الـ Store الخارجي - أي إضافة/إزالة بعد كده بتتحدّث محليًا
  // (Optimistic) من غير ما نعيد الجلب من السيرفر تاني
  useEffect(() => {
    if (!isStudent) {
      wishlistStore.setIds(new Set());
      return;
    }
    fetchMyWishlistIds()
      .then((data) => wishlistStore.setIds(new Set(data)))
      .catch(() => wishlistStore.setIds(new Set()));
  }, [isStudent]);

  return <>{children}</>;
}
