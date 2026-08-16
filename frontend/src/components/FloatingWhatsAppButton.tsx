import { useTranslation } from "react-i18next";
import { MessageCircle } from "lucide-react";

// نفس نمط SocialLoginButtons: زرار بيتفعّل بس لو فيه إعداد فعلي (رقم واتساب) - عشان محدش يشوف
// زرار "تواصل معنا" بيودّي لرابط وهمي أو رقم غير مفعّل، اللي بيضر المصداقية أكتر من إنه مفيدش
export function FloatingWhatsAppButton() {
  const { t } = useTranslation();
  const phoneNumber = import.meta.env.VITE_WHATSAPP_NUMBER;

  if (!phoneNumber) return null;

  return (
    <a
      href={`https://wa.me/${phoneNumber}`}
      target="_blank"
      rel="noopener noreferrer"
      aria-label={t("common.contactWhatsApp")}
      title={t("common.contactWhatsApp")}
      className="fixed bottom-5 end-5 z-40 flex h-14 w-14 items-center justify-center rounded-full bg-[#25D366] text-white shadow-lg shadow-ink/20 transition-transform hover:scale-105 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-pine"
    >
      <MessageCircle className="h-7 w-7" fill="currentColor" strokeWidth={0} />
    </a>
  );
}
