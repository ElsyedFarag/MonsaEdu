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

// jsdom برضه مش بتوفّر IntersectionObserver، واللي بتحتاجه مكتبة motion (whileInView) في
// Reveal.tsx عشان تعرف امتى القسم بقى ظاهر في الشاشة. الـ stub ده بيخلي أي observe() تنجح
// من غير ما تستدعي الـ callback فعليًا (كفاية عشان الـ component يترندر من غير كراش في
// الاختبارات - مش محتاجين نحاكي سلوك السكرول الحقيقي هنا)
class IntersectionObserverStub {
  observe() {}
  unobserve() {}
  disconnect() {}
  takeRecords() {
    return [];
  }
}
Object.defineProperty(window, "IntersectionObserver", {
  writable: true,
  value: IntersectionObserverStub,
});
Object.defineProperty(globalThis, "IntersectionObserver", {
  writable: true,
  value: IntersectionObserverStub,
});

// بيشيل أي component اتعمله render في اختبار قبل كده من الـ DOM بعد كل اختبار - من غير ده،
// اختبارات الـ component ممكن "تسرّب" لبعضها (اختبار تاني يلاقي عناصر من اختبار قبله لسه موجودة
// في الـ DOM ويدّي نتيجة غلط أو flaky)
afterEach(() => {
  cleanup();
});
