import { type FormEvent, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ShieldCheck } from "lucide-react";
import { useAuth } from "../../lib/auth/useAuth";
import { getApiErrorMessage } from "../../lib/api/client";
import { defaultCountryCode } from "../../lib/countryCodes";
import { Card } from "../../components/ui/Card";
import { Input } from "../../components/ui/Input";
import { PhoneInput } from "../../components/ui/PhoneInput";
import { Button } from "../../components/ui/Button";
import { SocialLoginButtons } from "../../components/SocialLoginButtons";
import { Seo } from "../../components/Seo";

// أول حرف يكتبه المستخدم هو اللي بيحدد الوضع: لو رقم أو "+"، يبقى غالبًا بيكتب رقم تليفون،
// فبنبدّل الحقل بالكامل لنفس PhoneInput المستخدم في صفحة إنشاء الحساب (اختيار كود الدولة +
// رقم محلي)، عشان القيمة النهائية تتخزن بنفس الصيغة الدولية (+201012345678) اللي اتسجّلت بيها
// وقت التسجيل بالظبط - الباك اند بيقارن Identifier بالـ Phone المخزّن مطابقة حرفية، فأي فرق في
// الصيغة (زي "01012345678" من غير كود الدولة) هيخلي تسجيل الدخول بالرقم يفشل رغم إن الرقم صح.
// لو أول حرف بيكتبه حرف إنجليزي أو @، يبقى غالبًا بيكتب إيميل، فبيفضل حقل نص عادي.
function isPhoneLikeIdentifier(value: string): boolean {
  return /^[\d+]/.test(value);
}

// بيحوّل أول حروف اتكتبت (زي "0" أو "01") لصيغة دولية كاملة فورًا (+20...)، بنفس منطق التنضيف
// المستخدم جوه PhoneInput نفسه (شيل أي رمز غير رقمي، وشيل صفر الشبكة المحلي في الأول)
function composeInitialPhoneValue(rawFirstChars: string): string {
  if (rawFirstChars.startsWith("+")) return rawFirstChars;
  const digits = rawFirstChars.replace(/\D/g, "").replace(/^0+/, "");
  return digits ? `${defaultCountryCode.dialCode}${digits}` : "";
}

export function LoginPage() {
  const { t } = useTranslation();
  const { login, verifyTwoFactor, resendTwoFactorCode } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();

  const [mode, setMode] = useState<"text" | "phone">("text");
  const [textIdentifier, setTextIdentifier] = useState("");
  const [phoneIdentifier, setPhoneIdentifier] = useState("");
  const identifier = mode === "phone" ? phoneIdentifier : textIdentifier;

  function handleTextIdentifierChange(raw: string) {
    if (isPhoneLikeIdentifier(raw)) {
      setMode("phone");
      setPhoneIdentifier(composeInitialPhoneValue(raw));
      setTextIdentifier("");
    } else {
      setTextIdentifier(raw);
    }
  }

  function handlePhoneIdentifierChange(value: string) {
    setPhoneIdentifier(value);
    // المستخدم مسح الرقم بالكامل - نرجّع الحقل لوضعه الطبيعي (نص عادي) عشان يقدر يكتب إيميل
    // بدل ما يفضل عالق في واجهة "رقم تليفون" فاضية
    if (!value) setMode("text");
  }

  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // لو الحساب محتاج 2FA، بنعرض خطوة تانية لكتابة الكود بدل ما نعمل Navigate على طول
  const [pendingUserId, setPendingUserId] = useState<number | null>(null);
  const [code, setCode] = useState("");
  const [isResending, setIsResending] = useState(false);
  const [resendMessage, setResendMessage] = useState<string | null>(null);

  const redirectAfterLogin = () => {
    const redirectTo = (location.state as { from?: Location })?.from?.pathname ?? "/dashboard";
    navigate(redirectTo, { replace: true });
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      const outcome = await login({ identifier, password });
      if (outcome.requiresTwoFactor) {
        setPendingUserId(outcome.userId);
      } else {
        redirectAfterLogin();
      }
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleVerifyTwoFactor = async (e: FormEvent) => {
    e.preventDefault();
    if (pendingUserId === null) return;
    setError(null);
    setIsSubmitting(true);
    try {
      await verifyTwoFactor(pendingUserId, code);
      redirectAfterLogin();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleResend = async () => {
    if (pendingUserId === null) return;
    setIsResending(true);
    setResendMessage(null);
    try {
      await resendTwoFactorCode(pendingUserId);
      setResendMessage(t("auth.login.twoFactor.resent"));
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsResending(false);
    }
  };

  if (pendingUserId !== null) {
    return (
      <div className="mx-auto flex min-h-[80vh] max-w-md flex-col justify-center px-6 py-12">
        <Seo title={t("auth.login.twoFactor.title")} noIndex />
        <h1 className="mb-8 text-center font-display text-3xl font-black text-ink">
          <span className="highlight-mark">{t("auth.login.twoFactor.title")}</span>
        </h1>

        <Card className="p-6 sm:p-8">
          <div className="mb-5 flex items-start gap-3 rounded-xl bg-pine-light p-4 text-pine">
            <ShieldCheck className="mt-0.5 h-5 w-5 shrink-0" />
            <p className="text-sm font-bold">{t("auth.login.twoFactor.instructions")}</p>
          </div>

          <form onSubmit={handleVerifyTwoFactor} className="flex flex-col gap-5">
            <Input
              label={t("auth.login.twoFactor.codeLabel")}
              name="code"
              value={code}
              onChange={(e) => setCode(e.target.value)}
              required
              inputMode="numeric"
              autoComplete="one-time-code"
              maxLength={6}
            />

            {error && <p className="text-sm text-clay">{error}</p>}
            {resendMessage && <p className="text-sm text-pine">{resendMessage}</p>}

            <Button type="submit" isLoading={isSubmitting} className="mt-2">
              {t("auth.login.twoFactor.submit")}
            </Button>

            <Button type="button" variant="ghost" isLoading={isResending} onClick={handleResend}>
              {t("auth.login.twoFactor.resend")}
            </Button>
          </form>
        </Card>
      </div>
    );
  }

  return (
    <div className="mx-auto flex min-h-[80vh] max-w-md flex-col justify-center px-6 py-12">
      <Seo title={t("auth.login.title")} noIndex />
      <h1 className="mb-8 text-center font-display text-3xl font-black text-ink">
        <span className="highlight-mark">{t("auth.login.title")}</span>
      </h1>

      <Card className="p-6 sm:p-8">
        <form onSubmit={handleSubmit} className="flex flex-col gap-5">
          {mode === "phone" ? (
            <PhoneInput
              label={t("auth.login.identifier")}
              value={phoneIdentifier}
              onChange={handlePhoneIdentifierChange}
              required
            />
          ) : (
            <Input
              label={t("auth.login.identifier")}
              name="identifier"
              value={textIdentifier}
              onChange={(e) => handleTextIdentifierChange(e.target.value)}
              required
              type="text"
              inputMode="text"
              autoComplete="username"
            />
          )}
          <Input
            label={t("auth.login.password")}
            name="password"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
            autoComplete="current-password"
          />
          <Link to="/forgot-password" className="-mt-3 text-sm font-bold text-ink/70 hover:text-ink hover:underline">
            {t("auth.login.forgotPassword")}
          </Link>

          {error && <p className="text-sm text-clay">{error}</p>}

          <Button type="submit" isLoading={isSubmitting} className="mt-2">
            {t("auth.login.submit")}
          </Button>
        </form>

        <div className="my-6 flex items-center gap-3 text-xs font-bold text-slate">
          <span className="h-px flex-1 bg-ink/10" />
          {t("auth.login.or")}
          <span className="h-px flex-1 bg-ink/10" />
        </div>
        <SocialLoginButtons />
      </Card>

      <p className="mt-6 text-center text-sm text-slate">
        {t("auth.login.noAccount")}{" "}
        <Link to="/register" className="font-bold text-ink underline decoration-marker decoration-2">
          {t("auth.login.createAccount")}
        </Link>
      </p>
    </div>
  );
}
