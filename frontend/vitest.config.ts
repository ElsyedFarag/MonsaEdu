import { defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";

// إعداد Vitest منفصل عن vite.config.ts عمدًا (مش بنستورد ونـ merge مع إعداد الـ dev/build العادي)
// عشان نتجنب تحميل VitePWA أثناء الاختبارات: الـ plugin ده بيحاول يعمل أشياء متعلقة بـ Service
// Worker/manifest مالهاش أي معنى في بيئة اختبار (jsdom، مفيش build حقيقي)، وممكن تبطّئ أو تكسر
// تشغيل الاختبارات من غير أي فايدة. Tailwind وReact plugins لسه محتاجينهم عشان الـ JSX وimport.css
// (لو استُخدم) يتقرأوا صح.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  test: {
    environment: "jsdom",
    globals: true,
    setupFiles: ["./src/test/setup.ts"],
    css: true,
    coverage: {
      provider: "v8",
      reporter: ["text", "html"],
      // بنستبعد ملفات الأنواع (types) والـ locales (بيانات ترجمة نصية بحتة، مفيش منطق فيها
      // يستاهل تغطية) ومدخل التطبيق (main.tsx بيوصل App، مش منطق بيتم اختباره لوحده)
      exclude: [
        "node_modules/**",
        "src/test/**",
        "src/main.tsx",
        "src/lib/i18n/locales/**",
        "**/*.d.ts",
        "**/*.config.*",
      ],
    },
  },
});
