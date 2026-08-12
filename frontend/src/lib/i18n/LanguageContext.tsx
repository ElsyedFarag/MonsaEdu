import { createContext, type ReactNode, useCallback, useEffect, useMemo, useState } from "react";
import i18n, { applyLanguageToDocument, STORAGE_KEY, type SupportedLanguage } from "./i18n";

interface LanguageContextValue {
  language: SupportedLanguage;
  toggleLanguage: () => void;
  setLanguage: (lang: SupportedLanguage) => void;
}

// eslint-disable-next-line react-refresh/only-export-components
export const LanguageContext = createContext<LanguageContextValue | undefined>(undefined);

export function LanguageProvider({ children }: { children: ReactNode }) {
  const [language, setLanguageState] = useState<SupportedLanguage>(i18n.language as SupportedLanguage);

  useEffect(() => {
    applyLanguageToDocument(language);
    localStorage.setItem(STORAGE_KEY, language);
    i18n.changeLanguage(language);
  }, [language]);

  const setLanguage = useCallback((lang: SupportedLanguage) => setLanguageState(lang), []);

  const toggleLanguage = useCallback(() => {
    setLanguageState((prev) => (prev === "ar" ? "en" : "ar"));
  }, []);

  // من غير useMemo هنا، كنا بنعمل object جديد كل render لأي سبب (حتى لو language نفسه ماتغيرش) -
  // وبما إن الـ Provider ده لافّ التطبيق كله، أي حاجة بتستخدم useLanguage() في أي مكان كانت
  // بتعيد الـ render بتاعها في كل مرة، حتى لو مفيش داعي فعلي (React.memo مش بيمنع ده لأن التحديث
  // جاي من الـ Context نفسه مش من الـ props)
  const value = useMemo<LanguageContextValue>(
    () => ({ language, toggleLanguage, setLanguage }),
    [language, toggleLanguage, setLanguage]
  );

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>;
}
