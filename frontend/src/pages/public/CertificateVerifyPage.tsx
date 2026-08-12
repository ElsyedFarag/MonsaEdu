import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Award, BadgeCheck, Printer, XCircle } from "lucide-react";
import { fetchCertificateVerification } from "../../lib/api/certificates";
import { getApiErrorMessage } from "../../lib/api/client";
import type { CertificateVerification } from "../../types/certificate";
import { Spinner } from "../../components/ui/Spinner";
import { Button } from "../../components/ui/Button";
import { Seo } from "../../components/Seo";

export function CertificateVerifyPage() {
  const { t, i18n } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const [certificate, setCertificate] = useState<CertificateVerification | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  function formatDate(iso: string) {
    const locale = i18n.language === "ar" ? "ar-EG" : "en-US";
    return new Date(iso).toLocaleDateString(locale, { year: "numeric", month: "long", day: "numeric" });
  }

  useEffect(() => {
    if (!id) return;
    fetchCertificateVerification(Number(id))
      .then(setCertificate)
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoading(false));
  }, [id]);

  if (isLoading) {
    return (
      <div className="flex min-h-[60vh] items-center justify-center">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  if (error || !certificate) {
    return (
      <div className="mx-auto max-w-lg py-20 text-center">
        <XCircle className="mx-auto h-12 w-12 text-clay" />
        <p className="mt-4 font-bold text-ink">{error ?? t("certificateVerify.notFound")}</p>
        <p className="mt-1 text-sm text-slate">{t("certificateVerify.checkNumber")}</p>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl px-4 py-10">
      <Seo
        title={t("certificateVerify.verificationNumber", { id: certificate.id })}
        description={t("certificateVerify.completedText") + certificate.courseTitle}
      />
      <div className="print:hidden mb-6 flex items-center justify-between">
        <div className="flex items-center gap-2 rounded-full bg-pine-light px-4 py-2 text-sm font-bold text-pine">
          <BadgeCheck className="h-4 w-4" />
          {t("certificateVerify.verifiedBadge")}
        </div>
        <Button variant="ghost" size="sm" onClick={() => window.print()}>
          <Printer className="h-4 w-4" />
          {t("certificateVerify.print")}
        </Button>
      </div>

      <div className="relative overflow-hidden rounded-3xl border-4 border-marker/70 bg-surface p-10 text-center shadow-lg sm:p-16">
        <Award className="mx-auto h-14 w-14 text-marker-dark" />
        <p className="mt-4 text-sm font-bold tracking-widest text-slate">{t("certificateVerify.completionLabel")}</p>
        <h1 className="highlight-mark mt-3 font-display text-3xl font-extrabold text-ink sm:text-4xl">
          {certificate.studentName}
        </h1>
        <p className="mt-6 text-lg text-ink/80">
          {t("certificateVerify.completedText")}
          <span className="mx-1.5 font-bold text-ink">"{certificate.courseTitle}"</span>
          {t("certificateVerify.underSupervisionOf")}
          <span className="mx-1.5 font-bold text-ink">{certificate.teacherName}</span>
        </p>

        <div className="mt-10 flex flex-col items-center justify-between gap-4 border-t border-ink/10 pt-6 text-sm text-slate sm:flex-row">
          <span>{t("certificateVerify.issuedAt", { date: formatDate(certificate.issuedAt) })}</span>
          <span>{t("certificateVerify.verificationNumber", { id: certificate.id })}</span>
        </div>
      </div>

      <p className="print:hidden mt-6 text-center text-sm text-slate">{t("certificateVerify.publicNote")}</p>
    </div>
  );
}
