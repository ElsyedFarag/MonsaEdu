import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { CheckCircle2, Clock, XCircle } from "lucide-react";
import { fetchPaymentStatus } from "../../lib/api/payments";
import { Card } from "../../components/ui/Card";
import { Spinner } from "../../components/ui/Spinner";

type ViewState = "checking" | "success" | "failed" | "timeout";

const POLL_INTERVAL_MS = 2500;
const MAX_ATTEMPTS = 16; // حوالي 40 ثانية

export function CheckoutReturnPage() {
  const { t } = useTranslation();
  const [searchParams] = useSearchParams();
  // بوابة الدفع بترجّع merchant_order_id ضمن رابط الرجوع، وده نفسه رقم الدفعة عندنا -
  // بس ده بس لمعرفة "أي دفعة نتابعها"، مش مصدر قرار النجاح؛ القرار الحقيقي بييجي من السيرفر (Webhook موقّع) بس
  const paymentId = Number(searchParams.get("merchant_order_id"));
  const [state, setState] = useState<ViewState>("checking");
  const [courseId, setCourseId] = useState<number | null>(null);
  const attemptsRef = useRef(0);

  useEffect(() => {
    if (!paymentId) {
      setState("failed");
      return;
    }

    let cancelled = false;

    const poll = async () => {
      try {
        const result = await fetchPaymentStatus(paymentId);
        if (cancelled) return;

        if (result.status === "Success") {
          setCourseId(result.courseId);
          setState("success");
          return;
        }
        if (result.status === "Failed") {
          setState("failed");
          return;
        }

        attemptsRef.current += 1;
        if (attemptsRef.current >= MAX_ATTEMPTS) {
          setState("timeout");
          return;
        }
        setTimeout(poll, POLL_INTERVAL_MS);
      } catch {
        if (!cancelled) setState("failed");
      }
    };

    poll();
    return () => {
      cancelled = true;
    };
  }, [paymentId]);

  return (
    <div className="mx-auto max-w-md py-20 text-center">
      <Card className="p-10">
        {state === "checking" && (
          <>
            <Spinner className="mx-auto h-10 w-10" />
            <h1 className="mt-4 font-display text-xl font-extrabold text-ink">{t("checkoutReturn.checking")}</h1>
            <p className="mt-2 text-sm text-slate">{t("checkoutReturn.checkingDetail")}</p>
          </>
        )}
        {state === "success" && (
          <>
            <CheckCircle2 className="mx-auto h-14 w-14 text-pine" />
            <h1 className="mt-4 font-display text-xl font-extrabold text-ink">{t("checkoutReturn.success")}</h1>
            <Link
              to={courseId ? "/dashboard/my-courses" : "/dashboard"}
              className="mt-6 inline-block rounded-xl bg-ink px-5 py-2.5 font-display font-bold text-paper hover:bg-ink-light"
            >
              {t("checkoutReturn.goToMyCourses")}
            </Link>
          </>
        )}
        {state === "failed" && (
          <>
            <XCircle className="mx-auto h-14 w-14 text-clay" />
            <h1 className="mt-4 font-display text-xl font-extrabold text-ink">{t("checkoutReturn.failed")}</h1>
            <p className="mt-2 text-sm text-slate">{t("checkoutReturn.failedDetail")}</p>
            <Link to="/" className="mt-6 inline-block font-bold text-pine hover:underline">
              {t("checkoutReturn.backHome")}
            </Link>
          </>
        )}
        {state === "timeout" && (
          <>
            <Clock className="mx-auto h-14 w-14 text-marker-dark" />
            <h1 className="mt-4 font-display text-xl font-extrabold text-ink">{t("checkoutReturn.timeout")}</h1>
            <p className="mt-2 text-sm text-slate">{t("checkoutReturn.timeoutDetail")}</p>
          </>
        )}
      </Card>
    </div>
  );
}
