import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterEach } from "vitest";

// jsdom (بيئة الاختبار) مش بتوفّر window.matchMedia افتراضيًا، لكن ThemeContext بيستخدمها
// عشان يحترم إعداد "الوضع الداكن" بتاع نظام تشغيل المستخدم (prefers-color-scheme) - بنعمل
// mock بسيط بيرجّع "مفيش تفضيل" (matches: false) ثابت لكل الاستعلامات، كفاية عشان أي component
// بيستخدم ThemeProvider يقدر يترندر في الاختبارات من غير كراش
Object.defineProperty(window, "matchMedia", {
  writable: true,
  value: (query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addListener: () => {},
    removeListener: () => {},
    addEventListener: () => {},
    removeEventListener: () => {},
    dispatchEvent: () => false,
  }),
});

// بيشيل أي component اتعمله render في اختبار قبل كده من الـ DOM بعد كل اختبار - من غير ده،
// اختبارات الـ component ممكن "تسرّب" لبعضها (اختبار تاني يلاقي عناصر من اختبار قبله لسه موجودة
// في الـ DOM ويدّي نتيجة غلط أو flaky)
afterEach(() => {
  cleanup();
});
