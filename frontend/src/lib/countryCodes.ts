export interface CountryCode {
  iso2: string;
  dialCode: string;
  nameAr: string;
  nameEn: string;
}

// مصر الأول بما إن المنصة موجّهة للسوق المصري بالأساس (فيها محافظات ومراكز مصرية في الـ lookups)،
// وبعدها باقي الدول العربية، وبعدها أشهر الدول التانية أبجديًا. القايمة مش شاملة كل دول العالم
// (ISO 3166 كامل) لكنها بتغطي الاستخدام المتوقع لمنصة تعليمية عربية؛ تقدر تتوسّع بسهولة لاحقًا
export const countryCodes: CountryCode[] = [
  { iso2: "EG", dialCode: "+20", nameAr: "مصر", nameEn: "Egypt" },
  { iso2: "SA", dialCode: "+966", nameAr: "السعودية", nameEn: "Saudi Arabia" },
  { iso2: "AE", dialCode: "+971", nameAr: "الإمارات", nameEn: "United Arab Emirates" },
  { iso2: "KW", dialCode: "+965", nameAr: "الكويت", nameEn: "Kuwait" },
  { iso2: "QA", dialCode: "+974", nameAr: "قطر", nameEn: "Qatar" },
  { iso2: "BH", dialCode: "+973", nameAr: "البحرين", nameEn: "Bahrain" },
  { iso2: "OM", dialCode: "+968", nameAr: "عُمان", nameEn: "Oman" },
  { iso2: "JO", dialCode: "+962", nameAr: "الأردن", nameEn: "Jordan" },
  { iso2: "LB", dialCode: "+961", nameAr: "لبنان", nameEn: "Lebanon" },
  { iso2: "SY", dialCode: "+963", nameAr: "سوريا", nameEn: "Syria" },
  { iso2: "IQ", dialCode: "+964", nameAr: "العراق", nameEn: "Iraq" },
  { iso2: "PS", dialCode: "+970", nameAr: "فلسطين", nameEn: "Palestine" },
  { iso2: "YE", dialCode: "+967", nameAr: "اليمن", nameEn: "Yemen" },
  { iso2: "LY", dialCode: "+218", nameAr: "ليبيا", nameEn: "Libya" },
  { iso2: "TN", dialCode: "+216", nameAr: "تونس", nameEn: "Tunisia" },
  { iso2: "DZ", dialCode: "+213", nameAr: "الجزائر", nameEn: "Algeria" },
  { iso2: "MA", dialCode: "+212", nameAr: "المغرب", nameEn: "Morocco" },
  { iso2: "SD", dialCode: "+249", nameAr: "السودان", nameEn: "Sudan" },
  { iso2: "MR", dialCode: "+222", nameAr: "موريتانيا", nameEn: "Mauritania" },
  { iso2: "SO", dialCode: "+252", nameAr: "الصومال", nameEn: "Somalia" },
  { iso2: "DJ", dialCode: "+253", nameAr: "جيبوتي", nameEn: "Djibouti" },
  { iso2: "KM", dialCode: "+269", nameAr: "جزر القمر", nameEn: "Comoros" },
  { iso2: "US", dialCode: "+1", nameAr: "الولايات المتحدة", nameEn: "United States" },
  { iso2: "CA", dialCode: "+1", nameAr: "كندا", nameEn: "Canada" },
  { iso2: "GB", dialCode: "+44", nameAr: "المملكة المتحدة", nameEn: "United Kingdom" },
  { iso2: "DE", dialCode: "+49", nameAr: "ألمانيا", nameEn: "Germany" },
  { iso2: "FR", dialCode: "+33", nameAr: "فرنسا", nameEn: "France" },
  { iso2: "IT", dialCode: "+39", nameAr: "إيطاليا", nameEn: "Italy" },
  { iso2: "ES", dialCode: "+34", nameAr: "إسبانيا", nameEn: "Spain" },
  { iso2: "NL", dialCode: "+31", nameAr: "هولندا", nameEn: "Netherlands" },
  { iso2: "TR", dialCode: "+90", nameAr: "تركيا", nameEn: "Turkey" },
  { iso2: "GR", dialCode: "+30", nameAr: "اليونان", nameEn: "Greece" },
  { iso2: "IN", dialCode: "+91", nameAr: "الهند", nameEn: "India" },
  { iso2: "PK", dialCode: "+92", nameAr: "باكستان", nameEn: "Pakistan" },
  { iso2: "CN", dialCode: "+86", nameAr: "الصين", nameEn: "China" },
  { iso2: "JP", dialCode: "+81", nameAr: "اليابان", nameEn: "Japan" },
  { iso2: "KR", dialCode: "+82", nameAr: "كوريا الجنوبية", nameEn: "South Korea" },
  { iso2: "MY", dialCode: "+60", nameAr: "ماليزيا", nameEn: "Malaysia" },
  { iso2: "ID", dialCode: "+62", nameAr: "إندونيسيا", nameEn: "Indonesia" },
  { iso2: "AU", dialCode: "+61", nameAr: "أستراليا", nameEn: "Australia" },
  { iso2: "BR", dialCode: "+55", nameAr: "البرازيل", nameEn: "Brazil" },
  { iso2: "RU", dialCode: "+7", nameAr: "روسيا", nameEn: "Russia" },
  { iso2: "ZA", dialCode: "+27", nameAr: "جنوب أفريقيا", nameEn: "South Africa" },
  { iso2: "NG", dialCode: "+234", nameAr: "نيجيريا", nameEn: "Nigeria" },
  { iso2: "ET", dialCode: "+251", nameAr: "إثيوبيا", nameEn: "Ethiopia" },
  { iso2: "MT", dialCode: "+356", nameAr: "مالطا", nameEn: "Malta" },
  { iso2: "CY", dialCode: "+357", nameAr: "قبرص", nameEn: "Cyprus" },
];

// إيموجي علم الدولة من كود ISO2 - كل حرف بيتحوّل لرمز "Regional Indicator" المقابل له
// (مفيش حاجة تتخزّن كصورة، ده Unicode بحت وبيشتغل في أي متصفح حديث)
export function countryFlagEmoji(iso2: string): string {
  return iso2
    .toUpperCase()
    .replace(/./g, (char) => String.fromCodePoint(127397 + char.charCodeAt(0)));
}

export const defaultCountryCode = countryCodes[0]; // مصر
