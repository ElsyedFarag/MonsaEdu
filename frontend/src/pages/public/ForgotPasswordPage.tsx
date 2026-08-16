import { type FormEvent, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { MailCheck } from "lucide-react";
import { requestPasswordReset } from "../../lib/api/auth";
import { getApiErrorMessage } from "../../lib/api/client";
import { Card } from "../../components/ui/Card";
import { Input } from "../../components/ui/Input";
import { Button } from "../../components/ui/Button";
import { Seo } from "../../components/Seo";

export function ForgotPasswordPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [isSent, setIsSent] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await requestPasswordReset(email);
      setIsSent(true);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="mx-auto flex min-h-[80vh] max-w-md flex-col justify-center px-6 py-12">
      <Seo title={t("auth.forgotPassword.title")} noIndex />
      <h1 className="mb-8 text-center font-display text-3xl font-black text-ink">
        <span className="highlight-mark">{t("auth.forgotPassword.title")}</span>
      </h1>

      <Card className="p-8">
        {isSent ? (
          <div className="flex flex-col items-center gap-4 text-center">
            <MailCheck className="h-12 w-12 text-pine" />
            <p className="text-ink">{t("auth.forgotPassword.sentMessage")}</p>
            <Button onClick={() => navigate("/reset-password", { state: { email } })} className="mt-2">
              {t("auth.forgotPassword.continue")}
            </Button>
          </div>
        ) : (
          <form onSubmit={handleSubmit} className="flex flex-col gap-5">
            <p className="text-sm text-slate">{t("auth.forgotPassword.description")}</p>
            <Input
              label={t("auth.forgotPassword.email")} name="email"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
              autoComplete="email"
            />
            {error && <p className="text-sm text-clay">{error}</p>}
            <Button type="submit" isLoading={isSubmitting} className="mt-2">
              {t("auth.forgotPassword.submit")}
            </Button>
          </form>
        )}
      </Card>

      <p className="mt-6 text-center text-sm text-slate">
        {t("auth.forgotPassword.rememberedPassword")}{" "}
        <Link to="/login" className="font-bold text-ink underline decoration-marker decoration-2">
          {t("auth.forgotPassword.backToLogin")}
        </Link>
      </p>
    </div>
  );
}
