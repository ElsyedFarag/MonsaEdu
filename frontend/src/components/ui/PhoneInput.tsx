import { useEffect, useMemo, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { ChevronDown, Search } from "lucide-react";
import clsx from "clsx";
import { countryCodes, defaultCountryCode, type CountryCode } from "../../lib/countryCodes";

interface PhoneInputProps {
  label?: string;
  value: string; // الرقم الكامل بصيغة دولية زي "+201012345678"، أو فاضي
  onChange: (value: string) => void;
  required?: boolean;
  error?: string;
  id?: string;
}

// رابط علم الدولة كصورة SVG بدل إيموجي، عشان يظهر بشكل موحّد في كل نظام تشغيل ومتصفح
// (إيموجي الأعلام مش بيتعرض صح على ويندوز مثلًا، فالصورة أضمن)
function flagUrl(iso2: string): string {
  return `https://flagcdn.com/${iso2.toLowerCase()}.svg`;
}

// بيقسم رقم كامل بصيغة دولية لكود الدولة + الرقم المحلي، عشان نقدر نعرض القيمتين منفصلين
// في الحقلين. لو الرقم متسجّلش بكود معروف من القايمة (أو فاضي)، بنرجّع مصر كافتراضي
function splitPhone(value: string): { dialCode: string; localNumber: string } {
  if (!value) return { dialCode: defaultCountryCode.dialCode, localNumber: "" };
  const match = [...countryCodes].sort((a, b) => b.dialCode.length - a.dialCode.length).find((c) => value.startsWith(c.dialCode));
  if (!match) return { dialCode: defaultCountryCode.dialCode, localNumber: value.replace(/^\+/, "") };
  return { dialCode: match.dialCode, localNumber: value.slice(match.dialCode.length) };
}

// قائمة منسدلة جاهزة لاختيار كود الدولة، بعلم واضح وخانة بحث بالاسم (عربي/إنجليزي) أو الكود،
// عشان المستخدم يلاقي دولته بسرعة من غير ما يفتّش في قايمة طويلة يدويًا
function CountryDropdown({
  selected,
  onSelect,
}: {
  selected: CountryCode;
  onSelect: (country: CountryCode) => void;
}) {
  const { t, i18n } = useTranslation();
  const isArabic = i18n.language === "ar";
  const [isOpen, setIsOpen] = useState(false);
  const [query, setQuery] = useState("");
  const wrapperRef = useRef<HTMLDivElement>(null);
  const searchRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    function handleClickOutside(e: MouseEvent) {
      if (wrapperRef.current && !wrapperRef.current.contains(e.target as Node)) {
        setIsOpen(false);
        setQuery("");
      }
    }
    function handleEscape(e: KeyboardEvent) {
      if (e.key === "Escape") {
        setIsOpen(false);
        setQuery("");
      }
    }
    document.addEventListener("mousedown", handleClickOutside);
    document.addEventListener("keydown", handleEscape);
    return () => {
      document.removeEventListener("mousedown", handleClickOutside);
      document.removeEventListener("keydown", handleEscape);
    };
  }, []);

  useEffect(() => {
    if (isOpen) {
      // بنركّز على خانة البحث تلقائي لما القايمة تتفتح
      requestAnimationFrame(() => searchRef.current?.focus());
    }
  }, [isOpen]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return countryCodes;
    return countryCodes.filter(
      (c) =>
        c.nameAr.includes(query.trim()) ||
        c.nameEn.toLowerCase().includes(q) ||
        c.dialCode.includes(q) ||
        c.iso2.toLowerCase().includes(q)
    );
  }, [query]);

  return (
    <div ref={wrapperRef} className="relative shrink-0">
      <button
        type="button"
        aria-label={t("auth.register.countryCode")}
        aria-expanded={isOpen}
        onClick={() => setIsOpen((v) => !v)}
        className={clsx(
          "flex h-full w-[5.25rem] items-center gap-1 rounded-lg border bg-surface px-2 py-2.5 text-ink sm:w-[6.5rem] sm:gap-1.5 sm:px-2.5",
          "focus:outline-none focus:ring-2 focus:ring-marker/60 focus:border-marker",
          "border-ink/15"
        )}
      >
        <img src={flagUrl(selected.iso2)} alt="" className="h-4 w-6 shrink-0 rounded-[2px] object-cover" loading="lazy" />
        <span className="truncate text-sm" dir="ltr">
          {selected.dialCode}
        </span>
        <ChevronDown className={clsx("ms-auto h-4 w-4 shrink-0 text-slate transition-transform", isOpen && "rotate-180")} />
      </button>

      {isOpen && (
        <div
          className="absolute start-0 top-[calc(100%+0.375rem)] z-50 flex max-h-72 w-64 max-w-[calc(100vw-2rem)] flex-col overflow-hidden rounded-xl border border-ink/10 bg-surface shadow-lg"
        >
          <div className="flex items-center gap-2 border-b border-ink/10 px-3 py-2">
            <Search className="h-4 w-4 shrink-0 text-slate" />
            <input
              ref={searchRef}
              type="text"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder={t("auth.register.searchCountry")}
              className="w-full bg-transparent text-sm text-ink placeholder:text-slate/60 focus:outline-none"
            />
          </div>
          <ul className="overflow-y-auto py-1">
            {filtered.length === 0 && (
              <li className="px-3 py-3 text-center text-sm text-slate">{t("auth.register.noCountryFound")}</li>
            )}
            {filtered.map((c) => (
              <li key={`${c.iso2}-${c.dialCode}`}>
                <button
                  type="button"
                  onClick={() => {
                    onSelect(c);
                    setIsOpen(false);
                    setQuery("");
                  }}
                  className={clsx(
                    "flex w-full items-center gap-2 px-3 py-2 text-sm text-ink hover:bg-paper-dim",
                    c.iso2 === selected.iso2 && c.dialCode === selected.dialCode && "bg-marker/10"
                  )}
                >
                  <img src={flagUrl(c.iso2)} alt="" className="h-4 w-6 shrink-0 rounded-[2px] object-cover" loading="lazy" />
                  <span className="flex-1 truncate text-start">{isArabic ? c.nameAr : c.nameEn}</span>
                  <span className="shrink-0 text-slate" dir="ltr">
                    {c.dialCode}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}

// حقل رقم موبايل بيدمج اختيار كود الدولة (بعلم وقايمة بحث جاهزة) مع الرقم المحلي، وبيرجّع
// للـ parent قيمة واحدة بصيغة دولية كاملة (+20...) عشان تتخزّن وتتبعت للباك اند جاهزة
export function PhoneInput({ label, value, onChange, required, error, id }: PhoneInputProps) {
  const { i18n } = useTranslation();
  const isArabic = i18n.language === "ar";
  const parsed = useMemo(() => splitPhone(value), [value]);
  const [dialCode, setDialCode] = useState(parsed.dialCode);

  const inputId = id ?? "phone";

  const selectedCountry = useMemo(
    () => countryCodes.find((c) => c.dialCode === dialCode) ?? defaultCountryCode,
    [dialCode]
  );

  const composeAndEmit = (nextDialCode: string, nextLocalNumber: string) => {
    // بنشيل أي صفر أو رمز غير رقمي في الأول (زي صفر الشبكة المحلي "01012345678") عشان الرقم
    // النهائي يبقى بصيغة دولية سليمة (E.164) زي "+201012345678" مش "+2001012345678"
    const digits = nextLocalNumber.replace(/\D/g, "").replace(/^0+/, "");
    onChange(digits ? `${nextDialCode}${digits}` : "");
  };

  return (
    <div className="flex flex-col gap-1.5">
      {label && (
        <label htmlFor={inputId} className="text-sm font-bold text-ink">
          {label}
        </label>
      )}
      <div className="flex gap-2">
        <CountryDropdown
          selected={selectedCountry}
          onSelect={(c) => {
            setDialCode(c.dialCode);
            composeAndEmit(c.dialCode, parsed.localNumber);
          }}
        />
        <input
          id={inputId}
          type="tel"
          inputMode="numeric"
          dir="ltr"
          required={required}
          value={parsed.localNumber}
          onChange={(e) => composeAndEmit(dialCode, e.target.value)}
          placeholder="1012345678"
          className={clsx(
            "min-w-0 flex-1 rounded-lg border bg-surface px-3 py-2.5 text-ink placeholder:text-slate/60 sm:px-4",
            "focus:outline-none focus:ring-2 focus:ring-marker/60 focus:border-marker",
            isArabic ? "text-right" : "text-left",
            error ? "border-clay" : "border-ink/15"
          )}
        />
      </div>
      {error && <span className="text-sm text-clay">{error}</span>}
    </div>
  );
}
