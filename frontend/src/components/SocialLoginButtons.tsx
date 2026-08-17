import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { socialLogin } from "../lib/api/auth";
import { fetchGrades } from "../lib/api/lookups";
import { getApiErrorMessage } from "../lib/api/client";
import { useAuth } from "../lib/auth/useAuth";
import type { Grade } from "../types/course";
import type { SocialProvider } from "../lib/auth/types";
import { Select } from "./ui/Select";
import { Button } from "./ui/Button";

const GOOGLE_CLIENT_ID = import.meta.env.VITE_GOOGLE_CLIENT_ID as string | undefined;
const FACEBOOK_APP_ID = import.meta.env.VITE_FACEBOOK_APP_ID as string | undefined;

function loadScriptOnce(src: string, id: string): Promise<void> {
  return new Promise((resolve, reject) => {
    if (document.getElementById(id)) {
      resolve();
      return;
    }
    const script = document.createElement("script");
    script.src = src;
    script.id = id;
    script.async = true;
    script.defer = true;
    script.onload = () => resolve();
    script.onerror = () => reject(new Error(`Failed to load ${src}`));
    document.body.appendChild(script);
  });
}

export function SocialLoginButtons() {
  const { t, i18n } = useTranslation();
  const navigate = useNavigate();
  const { applySocialLoginSession } = useAuth();
  const googleButtonRef = useRef<HTMLDivElement>(null);

  const [error, setError] = useState<string | null>(null);
  const [isProcessing, setIsProcessing] = useState(false);

  // بيانات الاستكمال لطالب جديد لسه محتاج يحدد مرحلته الدراسية قبل ما الحساب يتعمل
  const [pending, setPending] = useState<{ provider: SocialProvider; token: string; suggestedFullName: string | null } | null>(null);
  const [grades, setGrades] = useState<Grade[]>([]);
  const [gradeId, setGradeId] = useState("");

  const finishLogin = async (provider: SocialProvider, token: string, extraGradeId?: string) => {
    setError(null);
    setIsProcessing(true);
    try {
      const result = await socialLogin({
        provider,
        token,
        gradeId: extraGradeId ? Number(extraGradeId) : undefined,
      });

      if (result.needsProfileCompletion) {
        setPending({ provider, token, suggestedFullName: result.suggestedFullName });
        if (grades.length === 0) {
          fetchGrades().then(setGrades).catch(() => setGrades([]));
        }
        return;
      }

      applySocialLoginSession(result);
      setPending(null);
      navigate("/dashboard");
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsProcessing(false);
    }
  };

  useEffect(() => {
    if (!GOOGLE_CLIENT_ID) return;

    loadScriptOnce("https://accounts.google.com/gsi/client", "google-gsi-script")
      .then(() => {
        const google = (window as unknown as { google?: any }).google;
        if (!google || !googleButtonRef.current) return;

        google.accounts.id.initialize({
          client_id: GOOGLE_CLIENT_ID,
          callback: (response: { credential: string }) => finishLogin("Google", response.credential),
        });
        // عرض الزرار ثابت بالبكسل من جوجل (مش بينفع تحطّله "100%") - فبنقيس عرض الحاوية الفعلي
        // في اللحظة دي ونديه لجوجل، بدل عرض ثابت (320px) كان بيفيض برّا الكارت على شاشات
        // الموبايل الضيقة (زي كارت auth بعرض حوالي 224-260px على شاشة صغيرة)
        const containerWidth = googleButtonRef.current.offsetWidth || 320;
        google.accounts.id.renderButton(googleButtonRef.current, {
          theme: "outline",
          size: "large",
          width: Math.min(Math.max(containerWidth, 200), 400),
          locale: i18n.language,
        });
      })
      .catch(() => setError(t("socialLogin.googleLoadError")));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [i18n.language]);

  useEffect(() => {
    if (!FACEBOOK_APP_ID) return;

    const fbLocale = i18n.language === "ar" ? "ar_AR" : "en_US";
    loadScriptOnce(`https://connect.facebook.net/${fbLocale}/sdk.js`, "facebook-sdk-script").then(() => {
      const FB = (window as unknown as { FB?: any }).FB;
      FB?.init({ appId: FACEBOOK_APP_ID, version: "v21.0" });
    });
  }, [i18n.language]);

  const handleFacebookLogin = () => {
    const FB = (window as unknown as { FB?: any }).FB;
    if (!FB) {
      setError(t("socialLogin.facebookLoading"));
      return;
    }
    FB.login(
      (response: { authResponse?: { accessToken: string } }) => {
        if (response.authResponse?.accessToken) {
          finishLogin("Facebook", response.authResponse.accessToken);
        }
      },
      { scope: "email" }
    );
  };

  if (!GOOGLE_CLIENT_ID && !FACEBOOK_APP_ID) return null;

  if (pending) {
    return (
      <div className="flex flex-col gap-3 rounded-xl border border-ink/10 bg-ink/5 p-4">
        <p className="text-sm font-bold text-ink">
          {t("socialLogin.welcome", { name: pending.suggestedFullName ?? "" })}
        </p>
        <Select label={t("auth.register.grade")} name="grade" value={gradeId} onChange={(e) => setGradeId(e.target.value)} required>
          <option value="">{t("socialLogin.choose")}</option>
          {grades.map((g) => (
            <option key={g.id} value={g.id}>
              {g.name}
            </option>
          ))}
        </Select>
        {error && <p className="text-sm text-clay">{error}</p>}
        <Button
          type="button"
          isLoading={isProcessing}
          disabled={!gradeId}
          onClick={() => finishLogin(pending.provider, pending.token, gradeId)}
        >
          {t("socialLogin.completeSignup")}
        </Button>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-3">
      {GOOGLE_CLIENT_ID && <div ref={googleButtonRef} className="flex justify-center" />}
      {FACEBOOK_APP_ID && (
        <button
          type="button"
          onClick={handleFacebookLogin}
          disabled={isProcessing}
          className="flex items-center justify-center gap-2 rounded-xl border border-ink/15 bg-surface px-4 py-2.5 text-sm font-bold text-ink hover:bg-ink/5 disabled:opacity-50"
        >
          {t("socialLogin.continueWithFacebook")}
        </button>
      )}
      {error && <p className="text-center text-sm text-clay">{error}</p>}
    </div>
  );
}
