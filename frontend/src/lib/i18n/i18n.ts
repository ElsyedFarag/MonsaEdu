import i18n from "i18next";
import { initReactI18next } from "react-i18next";
import ar from "./locales/ar.json";
import en from "./locales/en.json";

export const STORAGE_KEY = "monsaedu-language";
export const supportedLanguages = ["ar", "en"] as const;
export type SupportedLanguage = (typeof supportedLanguages)[number];

function getInitialLanguage(): SupportedLanguage {
  const stored = localStorage.getItem(STORAGE_KEY);
  if (stored === "ar" || stored === "en") return stored;
  // افتراضيًا نعرض بالعربي، وهي اللغة الأساسية للمنصة، بدل ما نعتمد على لغة المتصفح
  return "ar";
}

i18n.use(initReactI18next).init({
  resources: {
    ar: { translation: ar },
    en: { translation: en },
  },
  lng: getInitialLanguage(),
  fallbackLng: "ar",
  interpolation: { escapeValue: false },
  returnNull: false,
});

export function applyLanguageToDocument(lang: SupportedLanguage) {
  document.documentElement.lang = lang;
  document.documentElement.dir = lang === "ar" ? "rtl" : "ltr";
}

applyLanguageToDocument(i18n.language as SupportedLanguage);

export default i18n;
