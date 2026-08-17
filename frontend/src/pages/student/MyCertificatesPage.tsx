import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Award, Download } from "lucide-react";
import { fetchMyCertificates } from "../../lib/api/certificates";
import type { MyCertificate } from "../../types/certificate";
import { Card } from "../../components/ui/Card";
import { Spinner } from "../../components/ui/Spinner";

export function MyCertificatesPage() {
  const { t, i18n } = useTranslation();
  const [certificates, setCertificates] = useState<MyCertificate[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  function formatDate(iso: string) {
    const locale = i18n.language === "ar" ? "ar-EG" : "en-US";
    return new Date(iso).toLocaleDateString(locale, { year: "numeric", month: "long", day: "numeric" });
  }

  useEffect(() => {
    fetchMyCertificates()
      .then(setCertificates)
      .finally(() => setIsLoading(false));
  }, []);

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("myCertificates.title")}</h1>

      {certificates.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <Award className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("myCertificates.noCertificates")}</p>
          <p className="mt-1 text-sm text-slate">{t("myCertificates.noCertificatesHint")}</p>
        </Card>
      ) : (
        <div className="mt-6 space-y-3">
          {certificates.map((cert) => (
            <Card key={cert.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
              <div className="flex items-center gap-3">
                <Award className="h-6 w-6 text-marker-dark" />
                <div>
                  <p className="font-bold text-ink">{cert.courseTitle}</p>
                  <p className="text-sm text-slate">
                    {cert.teacherName} · {t("myCertificates.issuedAt", { date: formatDate(cert.issuedAt) })}
                  </p>
                </div>
              </div>
              <Link
                to={`/certificates/${cert.id}`}
                target="_blank"
                className="flex items-center gap-1.5 text-sm font-bold text-pine hover:underline"
              >
                <Download className="h-4 w-4" />
                {t("myCertificates.viewCertificate")}
              </Link>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
