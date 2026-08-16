import { useEffect, useState } from "react";

const DISMISS_KEY = "monsaedu_pwa_install_dismissed";

// المتصفح مبيوفّرش type رسمي لـ BeforeInstallPromptEvent (لسه مش جزء من الـ DOM lib القياسية)
interface BeforeInstallPromptEvent extends Event {
  prompt: () => Promise<void>;
  userChoice: Promise<{ outcome: "accepted" | "dismissed" }>;
}

function isStandalone() {
  return (
    window.matchMedia?.("(display-mode: standalone)").matches ||
    // iOS Safari بيعرض العلامة دي على navigator بدل matchMedia لما يكون التطبيق متثبت بالفعل
    (navigator as Navigator & { standalone?: boolean }).standalone === true
  );
}

function isIos() {
  return /iphone|ipad|ipod/i.test(navigator.userAgent);
}

/**
 * بيدير منطق دعوة "ثبّت التطبيق": بيمسك بحدث beforeinstallprompt (المتاح في Chrome/Edge/معظم
 * متصفحات أندرويد) عشان نقدر نعرضه في وقتنا احنا (زرار مخصص) بدل ما نستنى شريط المتصفح التلقائي.
 * على iOS Safari الحدث ده مش موجود أصلًا (قيود آبل) - فبنرجّع canInstall=false ونعرض تلميح نصي
 * بدل زرار حقيقي (installViaPromptSupported يميّز الحالتين).
 */
export function usePwaInstallPrompt() {
  const [deferredPrompt, setDeferredPrompt] = useState<BeforeInstallPromptEvent | null>(null);
  const [isDismissed, setIsDismissed] = useState(() => localStorage.getItem(DISMISS_KEY) === "true");
  const [installed, setInstalled] = useState(isStandalone);

  useEffect(() => {
    function handleBeforeInstallPrompt(e: Event) {
      // بنمنع المتصفح من عرض الشريط التلقائي بتاعه، عشان نتحكم إحنا في التوقيت والتصميم
      e.preventDefault();
      setDeferredPrompt(e as BeforeInstallPromptEvent);
    }
    function handleAppInstalled() {
      setInstalled(true);
      setDeferredPrompt(null);
    }

    window.addEventListener("beforeinstallprompt", handleBeforeInstallPrompt);
    window.addEventListener("appinstalled", handleAppInstalled);
    return () => {
      window.removeEventListener("beforeinstallprompt", handleBeforeInstallPrompt);
      window.removeEventListener("appinstalled", handleAppInstalled);
    };
  }, []);

  async function promptInstall() {
    if (!deferredPrompt) return;
    await deferredPrompt.prompt();
    const { outcome } = await deferredPrompt.userChoice;
    if (outcome === "accepted") setInstalled(true);
    setDeferredPrompt(null);
  }

  function dismiss() {
    localStorage.setItem(DISMISS_KEY, "true");
    setIsDismissed(true);
  }

  const installViaPromptSupported = !!deferredPrompt;
  const showIosHint = isIos() && !installed && !isDismissed;
  const shouldShowBanner = !installed && !isDismissed && (installViaPromptSupported || showIosHint);

  return { shouldShowBanner, installViaPromptSupported, promptInstall, dismiss };
}
