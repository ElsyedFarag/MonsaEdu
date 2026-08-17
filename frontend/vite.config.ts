import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'
import { VitePWA } from 'vite-plugin-pwa'

// https://vite.dev/config/
export default defineConfig({
  plugins: [
    react(),
    tailwindcss(),
    VitePWA({
      // "autoUpdate": الـ Service Worker الجديد بيتفعّل تلقائيًا عند أول navigation جديدة (تبويب
      // جديد/إعادة تحميل) من غير ما يحتاج المستخدم يعمل حاجة - مناسب لمنصة تعليمية بيتغيّر فيها
      // المحتوى (امتحانات/بث مباشر) وما بينفعش يفضل مستخدم عالق على نسخة قديمة من التطبيق.
      registerType: 'autoUpdate',
      includeAssets: ['favicon.svg', 'icons/*.png'],
      manifest: {
        id: '/',
        name: 'منصة المعلّم — دروس خصوصية أونلاين',
        short_name: 'منصة المعلّم',
        description: 'منصة تعليم إلكتروني للدروس الخصوصية: مواد، امتحانات، بث مباشر، ومتابعة أول بأول.',
        lang: 'ar',
        dir: 'rtl',
        start_url: '/',
        scope: '/',
        display: 'standalone',
        orientation: 'portrait-primary',
        // نفس لون الخلفية/الهوية المستخدم في favicon.svg وشاشة التحميل (لمنع "وميض" لوني عند الفتح)
        background_color: '#FBF8F2',
        theme_color: '#14213D',
        categories: ['education'],
        // اختصارات سريعة بتظهر لما المستخدم يعمل ضغط مطوّل (Android) أو Force Touch (بعض
        // أجهزة iOS) على أيقونة التطبيق بعد التثبيت - بتوديه على طول لأكتر حاجتين هيحتاجهم
        // بشكل متكرر (تصفح المواد، ولوحة التحكم بتاعته) من غير ما يفتح التطبيق ويتنقّل يدوي.
        // مدعومة في Chrome/Edge على أندرويد؛ بتتجاهل بهدوء في المتصفحات اللي مش داعماها.
        shortcuts: [
          {
            name: 'تصفح المواد الدراسية',
            short_name: 'تصفح المواد',
            url: '/?utm_source=pwa_shortcut',
            icons: [{ src: '/icons/icon-192.png', sizes: '192x192', type: 'image/png' }],
          },
          {
            name: 'لوحة التحكم',
            short_name: 'لوحتي',
            url: '/dashboard?utm_source=pwa_shortcut',
            icons: [{ src: '/icons/icon-192.png', sizes: '192x192', type: 'image/png' }],
          },
        ],
        icons: [
          { src: '/icons/icon-192.png', sizes: '192x192', type: 'image/png', purpose: 'any' },
          { src: '/icons/icon-512.png', sizes: '512x512', type: 'image/png', purpose: 'any' },
          { src: '/icons/icon-192-maskable.png', sizes: '192x192', type: 'image/png', purpose: 'maskable' },
          { src: '/icons/icon-512-maskable.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' },
        ],
      },
      workbox: {
        // كل ملفات الـ build (JS/CSS/الخطوط المحلية/الأيقونات) بتتعمل لها Precache تلقائيًا وقت
        // البناء - يعني التطبيق (الهيكل العام: Shell) بيشتغل حتى من غير إنترنت بعد أول زيارة.
        globPatterns: ['**/*.{js,css,html,svg,png,ico,webmanifest}'],
        // نداءات الـ API (/api/*) ما بتتخزنش في الكاش عمدًا: بيانات زي حالة الاشتراك أو نتيجة
        // امتحان لازم تيجي طازة دايمًا من السيرفر، وتخزينها ممكن يعرض بيانات حساسة/قديمة لمستخدم
        // تاني على نفس الجهاز. الاستثناء الوحيد: طلبات GET لصور فعلية (أغلفة المواد) نتيجة كاش
        // خفيف يحسّن الأداء من غير خطورة بيانات حساسة.
        runtimeCaching: [
          {
            urlPattern: ({ request }) => request.destination === 'image',
            handler: 'StaleWhileRevalidate',
            options: {
              cacheName: 'monsaedu-images',
              expiration: { maxEntries: 100, maxAgeSeconds: 60 * 60 * 24 * 30 },
            },
          },
          {
            urlPattern: /^https:\/\/fonts\.(googleapis|gstatic)\.com\/.*/,
            handler: 'CacheFirst',
            options: {
              cacheName: 'monsaedu-fonts',
              expiration: { maxEntries: 20, maxAgeSeconds: 60 * 60 * 24 * 365 },
            },
          },
        ],
        // صفحة تنقّل (SPA) مش موجودة أوفلاين وميش API ولا أصل ثابت -> رجّع index.html نفسه
        // (React Router هيتولى تحديد أي صفحة تتعرض؛ لو محتاجة بيانات من السيرفر هتظهر رسالة
        // "مفيش اتصال" من التطبيق نفسه بدل صفحة أوفلاين فاضية من المتصفح)
        navigateFallback: '/index.html',
        navigateFallbackDenylist: [/^\/api\//, /^\/hangfire/],
      },
      devOptions: {
        // الـ Service Worker مُعطّل في وضع التطوير (npm run dev) عمدًا - بيسبب تعقيد في الـ HMR
        // ومحتاجش أصلًا وانت شغال محليًا. بيتفعّل تلقائيًا بس في نسخة الـ build (npm run build).
        enabled: false,
      },
    }),
  ],
})
