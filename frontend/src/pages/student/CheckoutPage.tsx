import { type FormEvent, useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { ShieldCheck, Wallet } from "lucide-react";
import { fetchCourseById } from "../../lib/api/courses";
import { fetchSubscriptionPlans } from "../../lib/api/lookups";
import { fetchEnabledPaymentMethods, initiatePayment } from "../../lib/api/payments";
import { fetchMyReferralOverview } from "../../lib/api/referral";
import { getApiErrorMessage } from "../../lib/api/client";
import type { CourseDetails } from "../../types/course";
import type { EnabledPaymentMethod, InitiatePaymentResult, PaymentMethod, SubscriptionPlan } from "../../types/payment";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Spinner } from "../../components/ui/Spinner";

export function CheckoutPage() {
  const { t } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();
  const id = Number(courseId);

  const [course, setCourse] = useState<CourseDetails | null>(null);
  const [plans, setPlans] = useState<SubscriptionPlan[]>([]);
  const [methods, setMethods] = useState<EnabledPaymentMethod[]>([]);
  const [planId, setPlanId] = useState("");
  const [method, setMethod] = useState<PaymentMethod>("Card");
  const [couponCode, setCouponCode] = useState("");
  const [walletBalance, setWalletBalance] = useState(0);
  const [useWalletCredit, setUseWalletCredit] = useState(false);
  const [invoice, setInvoice] = useState<InitiatePaymentResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    Promise.all([fetchCourseById(id), fetchSubscriptionPlans(), fetchEnabledPaymentMethods()])
      .then(([courseData, plansData, methodsData]) => {
        setCourse(courseData);
        setPlans(plansData);
        if (plansData.length > 0) setPlanId(String(plansData[0].id));
        setMethods(methodsData);
        if (methodsData.length > 0) setMethod(methodsData[0].method);
      })
      .finally(() => setIsLoading(false));

    // رصيد محفظة الإحالة اختياري بحت، فبنجيبه بشكل منفصل ومن غير ما نمنع باقي الصفحة من الظهور لو فشل
    fetchMyReferralOverview()
      .then((overview) => setWalletBalance(overview.walletBalance))
      .catch(() => setWalletBalance(0));
  }, [id]);

  const handleInitiate = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      const result = await initiatePayment({
        courseId: id,
        planId: Number(planId),
        method,
        couponCode: couponCode || undefined,
        useWalletCredit,
      });

      if (result.redirectUrl) {
        // تحويل فعلي لصفحة الدفع بتاعة البوابة (Paymob) - التأكيد النهائي بيحصل عن طريق السيرفر (Webhook)، مش من هنا
        window.location.href = result.redirectUrl;
        return;
      }

      // مفيش رابط تحويل: إما مبلغ صفر (كوبون خصم كامل، اتفعّل الاشتراك على طول) أو طريقة يدوية (تحويل بنكي)
      setInvoice(result);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  if (isLoading || !course) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-lg">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("checkout.title")}</h1>
      <p className="mt-1 text-slate">{course.title}</p>

      <Card className="mt-6 p-6">
        {!invoice ? (
          <form onSubmit={handleInitiate} className="flex flex-col gap-4">
            <Select label={t("checkout.subscriptionLength")} name="subscriptionLength" value={planId} onChange={(e) => setPlanId(e.target.value)} required>
              {plans.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.name}
                </option>
              ))}
            </Select>
            <Select label={t("checkout.paymentMethod")} name="paymentMethod" value={method} onChange={(e) => setMethod(e.target.value as PaymentMethod)}>
              {methods.map((m) => (
                <option key={m.method} value={m.method}>
                  {m.displayNameAr || t(`paymentMethods.${m.method}`)}
                </option>
              ))}
            </Select>
            {methods.find((m) => m.method === method)?.instructions && (
              <p className="-mt-2 rounded-lg bg-marker/10 p-3 text-sm text-ink/80">
                {methods.find((m) => m.method === method)?.instructions}
              </p>
            )}
            <Input label={t("checkout.couponCode")} name="couponCode" value={couponCode} onChange={(e) => setCouponCode(e.target.value)} />

            {walletBalance > 0 && (
              <label className="flex items-center gap-3 rounded-lg border border-ink/10 bg-ink/5 px-4 py-3 text-sm font-bold text-ink">
                <input
                  type="checkbox"
                  checked={useWalletCredit}
                  onChange={(e) => setUseWalletCredit(e.target.checked)}
                  className="h-4 w-4 shrink-0 rounded border-ink/20"
                />
                <Wallet className="h-4 w-4 text-marker-dark" />
                <span>{t("checkout.useWalletCredit", { amount: t("common.egpAmount", { amount: walletBalance }) })}</span>
              </label>
            )}

            {error && <p className="text-sm text-clay">{error}</p>}

            <Button type="submit" isLoading={isSubmitting}>
              {t("checkout.continueToPay")}
            </Button>
            <p className="flex items-center justify-center gap-1.5 text-center text-xs text-slate">
              <ShieldCheck className="h-4 w-4" />
              {t("checkout.securityNote")}
            </p>
          </form>
        ) : (
          <div className="flex flex-col gap-4 text-center">
            <div className="flex justify-between text-slate">
              <span>{t("checkout.total")}</span>
              <span>{t("common.egpAmount", { amount: invoice.finalAmount })}</span>
            </div>
            {invoice.referralCreditUsed > 0 && (
              <div className="flex justify-between text-sm text-pine">
                <span>{t("checkout.walletCreditApplied")}</span>
                <span>-{t("common.egpAmount", { amount: invoice.referralCreditUsed })}</span>
              </div>
            )}
            <p className="rounded-lg bg-marker/10 p-4 text-sm text-ink/80">
              {invoice.finalAmount === 0 ? t("checkout.freeActivated") : t("checkout.pendingReview")}
            </p>
          </div>
        )}
      </Card>
    </div>
  );
}
