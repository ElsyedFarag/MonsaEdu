import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Mail, Phone, ShieldAlert, X } from "lucide-react";
import {
  fetchVerificationStatus,
  sendEmailVerification,
  sendPhoneVerification,
  verifyEmail,
  verifyPhone,
  type VerificationStatus,
} from "../lib/api/auth";
import { getApiErrorMessage } from "../lib/api/client";
import { Button } from "./ui/Button";
import { Input } from "./ui/Input";

type Channel = "email" | "phone";

export function VerificationBanner() {
  const { t } = useTranslation();
  const [status, setStatus] = useState<VerificationStatus | null>(null);
  const [dismissed, setDismissed] = useState(false);
  const [activeChannel, setActiveChannel] = useState<Channel | null>(null);
  const [code, setCode] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isBusy, setIsBusy] = useState(false);
  const [resendMessage, setResendMessage] = useState<string | null>(null);

  useEffect(() => {
    fetchVerificationStatus()
      .then(setStatus)
      .catch(() => setStatus(null));
  }, []);

  const needsEmail = status?.hasEmail && !status.isEmailVerified;
  const needsPhone = status?.hasPhone && !status.isPhoneVerified;

  if (dismissed || !status || (!needsEmail && !needsPhone)) return null;

  const openChannel = async (channel: Channel) => {
    setActiveChannel(channel);
    setCode("");
    setError(null);
    setResendMessage(null);
    setIsBusy(true);
    try {
      if (channel === "email") await sendEmailVerification();
      else await sendPhoneVerification();
      setResendMessage(channel === "email" ? t("verification.emailCodeSent") : t("verification.phoneCodeSent"));
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  const handleVerify = async () => {
    if (!activeChannel || !code) return;
    setError(null);
    setIsBusy(true);
    try {
      if (activeChannel === "email") {
        await verifyEmail(code);
        setStatus((prev) => (prev ? { ...prev, isEmailVerified: true } : prev));
      } else {
        await verifyPhone(code);
        setStatus((prev) => (prev ? { ...prev, isPhoneVerified: true } : prev));
      }
      setActiveChannel(null);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsBusy(false);
    }
  };

  return (
    <div className="mb-4 rounded-xl border border-marker/50 bg-marker/10 p-4">
      <div className="flex items-start justify-between gap-3">
        <div className="flex items-start gap-2.5">
          <ShieldAlert className="mt-0.5 h-5 w-5 shrink-0 text-marker-dark" />
          <div>
            <p className="font-bold text-ink">{t("verification.banner")}</p>
            <div className="mt-2 flex flex-wrap gap-2">
              {needsEmail && (
                <Button type="button" size="sm" variant="ghost" onClick={() => openChannel("email")}>
                  <Mail className="h-4 w-4" />
                  {t("verification.confirmEmail")}
                </Button>
              )}
              {needsPhone && (
                <Button type="button" size="sm" variant="ghost" onClick={() => openChannel("phone")}>
                  <Phone className="h-4 w-4" />
                  {t("verification.confirmPhone")}
                </Button>
              )}
            </div>

            {activeChannel && (
              <div className="mt-3 flex flex-wrap items-end gap-2">
                <Input
                  label={t("verification.enterCode")} name="enterCode"
                  value={code}
                  onChange={(e) => setCode(e.target.value)}
                  maxLength={6}
                  inputMode="numeric"
                  className="w-40"
                />
                <Button type="button" size="sm" isLoading={isBusy} onClick={handleVerify} disabled={!code}>
                  {t("verification.confirm")}
                </Button>
                <button
                  type="button"
                  onClick={() => openChannel(activeChannel)}
                  className="text-xs font-bold text-ink/70 hover:underline"
                >
                  {t("verification.resend")}
                </button>
              </div>
            )}
            {resendMessage && <p className="mt-1 text-xs text-pine">{resendMessage}</p>}
            {error && <p className="mt-1 text-xs text-clay">{error}</p>}
          </div>
        </div>
        <button onClick={() => setDismissed(true)} className="shrink-0 rounded p-1 text-slate hover:bg-ink/5">
          <X className="h-4 w-4" />
        </button>
      </div>
    </div>
  );
}
