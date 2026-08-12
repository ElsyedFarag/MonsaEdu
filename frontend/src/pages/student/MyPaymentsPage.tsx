import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Receipt, Download } from "lucide-react";
import { downloadInvoice, fetchMyPayments } from "../../lib/api/payments";
import type { PaymentHistoryItem, PaymentStatus } from "../../types/payment";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";

const statusTones: Record<PaymentStatus, "neutral" | "success" | "warning" | "danger"> = {
  Pending: "warning",
  Success: "success",
  Failed: "danger",
  Refunded: "neutral",
};

export function MyPaymentsPage() {
  const { t, i18n } = useTranslation();
  const [payments, setPayments] = useState<PaymentHistoryItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [downloadingId, setDownloadingId] = useState<number | null>(null);

  const formatCurrency = (value: number) =>
    t("common.egpAmount", { amount: value.toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US", { maximumFractionDigits: 2 }) });

  const handleDownloadInvoice = async (p: PaymentHistoryItem) => {
    if (!p.invoiceNumber) return;
    setDownloadingId(p.id);
    try {
      await downloadInvoice(p.id, p.invoiceNumber);
    } finally {
      setDownloadingId(null);
    }
  };

  useEffect(() => {
    fetchMyPayments()
      .then(setPayments)
      .finally(() => setIsLoading(false));
  }, []);

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("payments.title")}</h1>
      <p className="mt-1 text-sm text-slate">{t("payments.subtitle")}</p>

      <div className="mt-6">
        {isLoading ? (
          <div className="flex justify-center py-20">
            <Spinner className="h-8 w-8" />
          </div>
        ) : payments.length === 0 ? (
          <Card className="p-10 text-center">
            <Receipt className="mx-auto h-10 w-10 text-slate/50" />
            <p className="mt-4 font-bold text-ink">{t("payments.empty")}</p>
          </Card>
        ) : (
          <div className="space-y-2">
            {payments.map((p) => (
              <Card key={p.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
                <div>
                  <div className="flex items-center gap-2">
                    <p className="font-display font-bold text-ink">{formatCurrency(p.amount)}</p>
                    <Badge tone={statusTones[p.status]}>{t(`paymentStatuses.${p.status}`)}</Badge>
                  </div>
                  <p className="mt-1 text-sm text-slate">
                    {t(`paymentMethods.${p.method}`)}
                    {p.invoiceNumber && ` · ${t("payments.invoiceNumber", { number: p.invoiceNumber })}`}
                    {" · "}
                    {new Date(p.createdAt).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US", {
                      year: "numeric",
                      month: "long",
                      day: "numeric",
                    })}
                  </p>
                  {p.status === "Refunded" && p.refundReason && (
                    <p className="mt-1 text-sm text-clay">{t("payments.refundReason", { reason: p.refundReason })}</p>
                  )}
                </div>
                {p.invoiceNumber && (
                  <Button
                    size="sm"
                    variant="secondary"
                    isLoading={downloadingId === p.id}
                    onClick={() => handleDownloadInvoice(p)}
                  >
                    <Download className="h-4 w-4" />
                    {t("payments.downloadInvoice")}
                  </Button>
                )}
              </Card>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
