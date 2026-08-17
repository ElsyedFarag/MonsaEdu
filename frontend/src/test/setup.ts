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

// jsdom مش بتوفّر IntersectionObserver برضه، ومكتبة motion (Framer Motion) بتستخدمه في
// whileInView عشان حركات الظهور عند السكرول (Reveal component) - بدون الـ mock ده، أي صفحة
// فيها Reveal (زي HomePage) هتكراش في الاختبارات بـ "IntersectionObserver is not defined".
// الـ mock بسيط: بيعتبر أي عنصر بيتراقب "ظاهر" على طول (isIntersecting: true) فورًا، يعني
// محتوى الـ Reveal بيظهر على طول في الاختبارات بدل ما يفضل مخفي منتظر سكرول مش هيحصل أصلًا
// في بيئة jsdom - نفس فلسفة الـ fallback اللي كانت موجودة في useInView القديم.
class MockIntersectionObserver implements IntersectionObserver {
  readonly root: Element | Document | null = null;
  readonly rootMargin: string = "";
  readonly scrollMargin: string = "";
  readonly thresholds: ReadonlyArray<number> = [];
  private callback: IntersectionObserverCallback;

  constructor(callback: IntersectionObserverCallback) {
    this.callback = callback;
  }

  observe(target: Element) {
    this.callback(
      [{ isIntersecting: true, target } as IntersectionObserverEntry],
      this
    );
  }
  unobserve() {}
  disconnect() {}
  takeRecords(): IntersectionObserverEntry[] {
    return [];
  }
}

Object.defineProperty(window, "IntersectionObserver", {
  writable: true,
  value: MockIntersectionObserver,
});
Object.defineProperty(globalThis, "IntersectionObserver", {
  writable: true,
  value: MockIntersectionObserver,
});

// بيشيل أي component اتعمله render في اختبار قبل كده من الـ DOM بعد كل اختبار - من غير ده،
// اختبارات الـ component ممكن "تسرّب" لبعضها (اختبار تاني يلاقي عناصر من اختبار قبله لسه موجودة
// في الـ DOM ويدّي نتيجة غلط أو flaky)
afterEach(() => {
  cleanup();
});
