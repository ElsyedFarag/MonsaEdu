import { useTranslation } from "react-i18next";
import { Download, X } from "lucide-react";
import { usePwaInstallPrompt } from "../lib/hooks/usePwaInstallPrompt";
import { Button } from "./ui/Button";

// موجود في bottom-start عمدًا - عكس FloatingWhatsAppButton اللي في bottom-end - عشان الاتنين
// يقدروا يظهروا مع بعض من غير ما يتصادموا فوق بعض على الموبايل (أضيق مساحة شاشة)
export function PwaInstallBanner() {
  const { t } = useTranslation();
  const { shouldShowBanner, installViaPromptSupported, promptInstall, dismiss } = usePwaInstallPrompt();

  if (!shouldShowBanner) return null;

  return (
    <div className="fixed bottom-5 start-5 z-40 flex max-w-sm items-start gap-3 rounded-2xl border border-ink/10 bg-surface p-4 shadow-lg shadow-ink/10">
      <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-marker/15 text-marker-dark">
        <Download className="h-5 w-5" />
      </div>
      <div className="min-w-0 flex-1">
        <p className="font-display text-sm font-bold text-ink">{t("pwaInstall.title")}</p>
        <p className="mt-0.5 text-xs leading-relaxed text-slate">
          {installViaPromptSupported ? t("pwaInstall.description") : t("pwaInstall.iosHint")}
        </p>
        {installViaPromptSupported && (
          <Button variant="secondary" size="sm" onClick={promptInstall} className="mt-3">
            {t("pwaInstall.installButton")}
          </Button>
        )}
      </div>
      <button
        type="button"
        onClick={dismiss}
        aria-label={t("pwaInstall.dismissButton")}
        className="shrink-0 rounded-lg p-1 text-slate/60 hover:bg-ink/5 hover:text-ink"
      >
        <X className="h-4 w-4" />
      </button>
    </div>
  );
}
