import { type FormEvent, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Wallet, TrendingUp, Clock, Send } from "lucide-react";
import { fetchMyEarnings, requestWithdraw } from "../../lib/api/payments";
import { getApiErrorMessage } from "../../lib/api/client";
import type { TeacherEarnings } from "../../types/payment";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Spinner } from "../../components/ui/Spinner";

const withdrawMethodValues = ["BankTransfer", "VodafoneCash", "Wallet"] as const;

function StatCard({ icon: Icon, label, value }: { icon: typeof Wallet; label: string; value: string }) {
  return (
    <Card className="p-5">
      <Icon className="h-6 w-6 text-marker-dark" />
      <p className="mt-3 font-display text-2xl font-black text-ink">{value}</p>
      <p className="mt-1 text-sm text-slate">{label}</p>
    </Card>
  );
}

export function EarningsPage() {
  const { t } = useTranslation();
  const [earnings, setEarnings] = useState<TeacherEarnings | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  const [amount, setAmount] = useState("");
  const [method, setMethod] = useState<string>(withdrawMethodValues[0]);
  const [accountDetails, setAccountDetails] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const formatCurrency = (value: number) => t("common.egpAmount", { amount: value.toLocaleString(undefined, { maximumFractionDigits: 2 }) });

  const load = () => {
    setIsLoading(true);
    fetchMyEarnings()
      .then(setEarnings)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, []);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccessMessage(null);

    const numericAmount = Number(amount);
    if (!numericAmount || numericAmount <= 0) {
      setError(t("teacherEarnings.invalidAmount"));
      return;
    }
    if (!accountDetails.trim()) {
      setError(t("teacherEarnings.missingAccountDetails"));
      return;
    }

    setIsSubmitting(true);
    try {
      await requestWithdraw({ amount: numericAmount, method, accountDetails: accountDetails.trim() });
      setSuccessMessage(t("teacherEarnings.requestSent"));
      setAmount("");
      setAccountDetails("");
      load();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("teacherEarnings.title")}</h1>

      <div className="mt-6 grid grid-cols-1 gap-4 sm:grid-cols-3">
        <StatCard icon={Wallet} label={t("teacherEarnings.availableBalance")} value={formatCurrency(earnings?.walletBalance ?? 0)} />
        <StatCard icon={TrendingUp} label={t("teacherEarnings.totalEarnings")} value={formatCurrency(earnings?.totalEarnings ?? 0)} />
        <StatCard icon={Clock} label={t("teacherEarnings.pendingWithdrawals")} value={formatCurrency(earnings?.pendingWithdrawals ?? 0)} />
      </div>

      <Card className="mt-6 p-6">
        <h2 className="font-display text-lg font-bold text-ink">{t("teacherEarnings.newRequest")}</h2>
        <p className="mt-1 text-sm text-slate">{t("teacherEarnings.newRequestNote")}</p>

        <form onSubmit={handleSubmit} className="mt-5 space-y-4">
          {error && <p className="rounded-lg bg-clay-light px-4 py-2.5 text-sm font-bold text-clay">{error}</p>}
          {successMessage && (
            <p className="rounded-lg bg-pine-light px-4 py-2.5 text-sm font-bold text-pine">{successMessage}</p>
          )}

          <Input
            label={t("teacherEarnings.amountLabel")} name="amountLabel"
            type="number"
            min={1}
            step="0.01"
            value={amount}
            onChange={(e) => setAmount(e.target.value)}
            placeholder={t("teacherEarnings.amountPlaceholder")}
            required
          />

          <Select label={t("teacherEarnings.methodLabel")} name="methodLabel" value={method} onChange={(e) => setMethod(e.target.value)}>
            {withdrawMethodValues.map((m) => (
              <option key={m} value={m}>
                {t(`paymentMethods.${m}`)}
              </option>
            ))}
          </Select>

          <Input
            label={t("teacherEarnings.accountDetailsLabel")} name="accountDetailsLabel"
            value={accountDetails}
            onChange={(e) => setAccountDetails(e.target.value)}
            placeholder={t("teacherEarnings.accountDetailsPlaceholder")}
            required
          />

          <Button type="submit" isLoading={isSubmitting}>
            <Send className="h-4 w-4" />
            {t("teacherEarnings.sendRequest")}
          </Button>
        </form>
      </Card>
    </div>
  );
}
