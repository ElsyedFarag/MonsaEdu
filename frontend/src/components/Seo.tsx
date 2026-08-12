import { useEffect } from "react";
import { useLocation } from "react-router-dom";

const SITE_NAME = "منصة المعلّم";
const DEFAULT_IMAGE = "/og-image.png";

// عنوان الموقع المطلق (بدون Slash في الآخر) - محتاجينه عشان روابط canonical/Open Graph لازم
// تكون Absolute URLs، مش مسارات نسبية، عشان تشتغل صح لما تتشارك على فيسبوك/واتساب/تويتر.
// لو VITE_SITE_URL مش متحدد (مثلاً وقت التطوير المحلي)، بنرجع لعنوان الصفحة الحالي نفسه.
const SITE_URL = (import.meta.env.VITE_SITE_URL || window.location.origin).replace(/\/$/, "");

interface SeoProps {
  /** عنوان الصفحة (من غير اسم الموقع - بيتضاف تلقائيًا في الآخر) */
  title: string;
  /** وصف قصير (150-160 حرف تقريبًا) يظهر في نتائج البحث ومعاينة المشاركة */
  description?: string;
  /** رابط صورة للمشاركة (Open Graph/Twitter) - نسبي أو مطلق. افتراضيًا صورة الموقع العامة */
  image?: string;
  /** امنع فهرسة الصفحة دي في محركات البحث (لصفحات خاصة زي تسجيل الدخول أو نتيجة امتحان) */
  noIndex?: boolean;
  /** نوع محتوى Open Graph - "website" افتراضيًا، أو "profile" لصفحة مدرس مثلًا */
  type?: "website" | "profile" | "article";
}

function upsertMeta(selector: string, attrs: Record<string, string>) {
  let el = document.head.querySelector<HTMLMetaElement>(selector);
  if (!el) {
    el = document.createElement("meta");
    document.head.appendChild(el);
  }
  for (const [key, value] of Object.entries(attrs)) el.setAttribute(key, value);
}

function upsertLink(rel: string, href: string) {
  let el = document.head.querySelector<HTMLLinkElement>(`link[rel="${rel}"]`);
  if (!el) {
    el = document.createElement("link");
    el.setAttribute("rel", rel);
    document.head.appendChild(el);
  }
  el.setAttribute("href", href);
}

function toAbsoluteUrl(path: string) {
  if (/^https?:\/\//i.test(path)) return path;
  return `${SITE_URL}${path.startsWith("/") ? "" : "/"}${path}`;
}

/**
 * بيحدّث عنوان الصفحة وميتا الوصف وروابط Open Graph/Twitter/canonical ديناميكيًا عند تحميل
 * أي صفحة عامة (Client-Side Rendering، مفيش SSR في المشروع ده). المكوّن ده بيعدّل الـ <head>
 * مباشرة (بدون أي مكتبة خارجية زي react-helmet) لأنه استخدام بسيط: تحديث وقت الـ mount بس.
 *
 * ⚠️ ملحوظة مهمة عن SEO: بما إن التطبيق SPA بالكامل (Client-Side Rendering)، البوتات اللي
 * بتنفّذ جافاسكريبت فعليًا (Googlebot الحديث) هتشوف التحديثات دي، لكن بوتات تانية بسيطة (بعض
 * أدوات معاينة الروابط القديمة) ممكن تشوف بس القيم الافتراضية الثابتة في index.html. لفهرسة
 * أدق لصفحات المواد (الأهم تجاريًا لمحركات البحث)، الحل الأمثل مستقبلًا Prerendering أو SSR
 * حقيقي (مثلاً عبر Vite SSR أو Next.js) - راجع تنويه الفجوة في تقييم المشروع.
 */
export function Seo({ title, description, image, noIndex = false, type = "website" }: SeoProps) {
  const location = useLocation();

  useEffect(() => {
    const fullTitle = `${title} | ${SITE_NAME}`;
    const canonicalUrl = toAbsoluteUrl(location.pathname);
    const imageUrl = toAbsoluteUrl(image || DEFAULT_IMAGE);

    document.title = fullTitle;

    upsertMeta('meta[name="description"]', { name: "description", content: description ?? "" });
    upsertMeta('meta[name="robots"]', { name: "robots", content: noIndex ? "noindex, nofollow" : "index, follow" });
    upsertLink("canonical", canonicalUrl);

    upsertMeta('meta[property="og:type"]', { property: "og:type", content: type });
    upsertMeta('meta[property="og:site_name"]', { property: "og:site_name", content: SITE_NAME });
    upsertMeta('meta[property="og:title"]', { property: "og:title", content: fullTitle });
    upsertMeta('meta[property="og:description"]', { property: "og:description", content: description ?? "" });
    upsertMeta('meta[property="og:image"]', { property: "og:image", content: imageUrl });
    upsertMeta('meta[property="og:url"]', { property: "og:url", content: canonicalUrl });

    upsertMeta('meta[name="twitter:title"]', { name: "twitter:title", content: fullTitle });
    upsertMeta('meta[name="twitter:description"]', { name: "twitter:description", content: description ?? "" });
    upsertMeta('meta[name="twitter:image"]', { name: "twitter:image", content: imageUrl });
    // لا حاجة لإعادة كتابة twitter:card هنا - نفس القيمة summary_large_image ثابتة لكل الصفحات
  }, [title, description, image, noIndex, type, location.pathname]);

  return null;
}
