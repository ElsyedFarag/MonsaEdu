import { useEffect, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { Gift, Wallet, Users, CheckCircle2, Copy, Check } from "lucide-react";
import { fetchMyReferralOverview } from "../../lib/api/referral";
import type { MyReferralOverview, ReferralStatus } from "../../types/referral";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Badge } from "../../components/ui/Badge";
import { Spinner } from "../../components/ui/Spinner";

function StatCard({ icon: Icon, label, value }: { icon: typeof Wallet; label: string; value: string }) {
  return (
    <Card className="p-5">
      <Icon className="h-6 w-6 text-marker-dark" />
      <p className="mt-3 font-display text-2xl font-black text-ink">{value}</p>
      <p className="mt-1 text-sm text-slate">{label}</p>
    </Card>
  );
}

const statusTone: Record<ReferralStatus, "success" | "warning" | "neutral"> = {
  Rewarded: "success",
  Pending: "warning",
  Cancelled: "neutral",
};

export function MyReferralsPage() {
  const { t } = useTranslation();
  const [overview, setOverview] = useState<MyReferralOverview | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [copied, setCopied] = useState(false);

  const formatCurrency = (value: number) =>
    t("common.egpAmount", { amount: value.toLocaleString(undefined, { maximumFractionDigits: 2 }) });

  useEffect(() => {
    fetchMyReferralOverview()
      .then(setOverview)
      .finally(() => setIsLoading(false));
  }, []);

  const shareLink = useMemo(() => {
    if (!overview) return "";
    return `${window.location.origin}/register?ref=${overview.referralCode}`;
  }, [overview]);

  const handleCopy = async () => {
    if (!shareLink) return;
    try {
      await navigator.clipboard.writeText(shareLink);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      // فشل النسخ التلقائي (متصفح قديم أو صلاحيات محجوبة) - المستخدم يقدر ينسخ يدويًا من الحقل الظاهر أصلًا
    }
  };

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  if (!overview) return null;

  return (
    <div className="mx-auto max-w-3xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("referrals.title")}</h1>
      <p className="mt-1 text-sm text-slate">{t("referrals.subtitle", { amount: overview.referrerRewardAmount })}</p>

      <div className="mt-6 grid grid-cols-1 gap-4 sm:grid-cols-3">
        <StatCard icon={Wallet} label={t("referrals.walletBalance")} value={formatCurrency(overview.walletBalance)} />
        <StatCard icon={Users} label={t("referrals.totalReferred")} value={String(overview.totalReferred)} />
        <StatCard icon={CheckCircle2} label={t("referrals.totalRewarded")} value={String(overview.totalRewarded)} />
      </div>

      <Card className="mt-6 p-6">
        <div className="flex items-center gap-2">
          <Gift className="h-5 w-5 text-marker-dark" />
          <h2 className="font-display text-lg font-bold text-ink">{t("referrals.shareTitle")}</h2>
        </div>
        <p className="mt-1 text-sm text-slate">
          {t("referrals.shareNote", { discount: overview.referredDiscountPercentage })}
        </p>

        <div className="mt-4 flex flex-col gap-3 sm:flex-row">
          <div className="flex-1 rounded-lg border border-ink/10 bg-ink/5 px-4 py-3 font-mono text-sm text-ink" dir="ltr">
            {shareLink}
          </div>
          <Button type="button" onClick={handleCopy} className="shrink-0">
            {copied ? <Check className="h-4 w-4" /> : <Copy className="h-4 w-4" />}
            {copied ? t("referrals.copied") : t("referrals.copyLink")}
          </Button>
        </div>

        <p className="mt-3 text-center font-display text-xl font-black tracking-widest text-ink" dir="ltr">
          {overview.referralCode}
        </p>
      </Card>

      <Card className="mt-6 p-6">
        <h2 className="font-display text-lg font-bold text-ink">{t("referrals.listTitle")}</h2>

        {overview.referrals.length === 0 ? (
          <p className="mt-4 text-sm text-slate">{t("referrals.empty")}</p>
        ) : (
          <div className="mt-4 divide-y divide-ink/10">
            {overview.referrals.map((r) => (
              <div key={r.id} className="flex items-center justify-between gap-3 py-3">
                <div>
                  <p className="font-bold text-ink">{r.referredFullName}</p>
                  <p className="text-xs text-slate">{new Date(r.createdAt).toLocaleDateString()}</p>
                </div>
                <div className="flex items-center gap-3">
                  {r.status === "Rewarded" && r.rewardAmount != null && (
                    <span className="text-sm font-bold text-pine">+{formatCurrency(r.rewardAmount)}</span>
                  )}
                  <Badge tone={statusTone[r.status]}>{t(`referrals.status.${r.status}`)}</Badge>
                </div>
              </div>
            ))}
          </div>
        )}
      </Card>
    </div>
  );
}
