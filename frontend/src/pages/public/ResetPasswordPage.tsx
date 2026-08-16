import { type FormEvent, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { CheckCircle2 } from "lucide-react";
import { resetPassword } from "../../lib/api/auth";
import { getApiErrorMessage } from "../../lib/api/client";
import { Card } from "../../components/ui/Card";
import { Input } from "../../components/ui/Input";
import { Button } from "../../components/ui/Button";
import { Seo } from "../../components/Seo";

export function ResetPasswordPage() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const location = useLocation();
  const prefilledEmail = (location.state as { email?: string })?.email ?? "";

  const [email, setEmail] = useState(prefilledEmail);
  const [code, setCode] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isDone, setIsDone] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await resetPassword({ email, code, newPassword });
      setIsDone(true);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="mx-auto flex min-h-[80vh] max-w-md flex-col justify-center px-6 py-12">
      <Seo title={t("auth.resetPassword.title")} noIndex />
      <h1 className="mb-8 text-center font-display text-3xl font-black text-ink">
        <span className="highlight-mark">{t("auth.resetPassword.title")}</span>
      </h1>

      <Card className="p-8">
        {isDone ? (
          <div className="flex flex-col items-center gap-4 text-center">
            <CheckCircle2 className="h-12 w-12 text-pine" />
            <p className="text-ink">{t("auth.resetPassword.doneMessage")}</p>
            <Button onClick={() => navigate("/login")} className="mt-2">
              {t("auth.resetPassword.goToLogin")}
            </Button>
          </div>
        ) : (
          <form onSubmit={handleSubmit} className="flex flex-col gap-5">
            <Input
              label={t("auth.resetPassword.email")} name="email"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              required
            />
            <Input
              label={t("auth.resetPassword.code")} name="code"
              value={code}
              onChange={(e) => setCode(e.target.value)}
              required
              maxLength={6}
              inputMode="numeric"
            />
            <Input
              label={t("auth.resetPassword.newPassword")} name="newPassword"
              type="password"
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              required
              minLength={8}
              autoComplete="new-password"
            />

            {error && <p className="text-sm text-clay">{error}</p>}

            <Button type="submit" isLoading={isSubmitting} className="mt-2">
              {t("auth.resetPassword.submit")}
            </Button>
          </form>
        )}
      </Card>

      <p className="mt-6 text-center text-sm text-slate">
        {t("auth.resetPassword.needNewCode")}{" "}
        <Link to="/forgot-password" className="font-bold text-ink underline decoration-marker decoration-2">
          {t("auth.resetPassword.requestAgain")}
        </Link>
      </p>
    </div>
  );
}
