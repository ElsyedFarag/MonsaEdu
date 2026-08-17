import { type FormEvent, useEffect, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import clsx from "clsx";
import { useAuth } from "../../lib/auth/useAuth";
import { getApiErrorMessage } from "../../lib/api/client";
import { fetchCenters, fetchGovernorates, fetchGrades } from "../../lib/api/lookups";
import type { Center, Governorate } from "../../lib/api/lookups";
import type { Grade } from "../../types/course";
import { Card } from "../../components/ui/Card";
import { Input } from "../../components/ui/Input";
import { PhoneInput } from "../../components/ui/PhoneInput";
import { Select } from "../../components/ui/Select";
import { Button } from "../../components/ui/Button";
import { SocialLoginButtons } from "../../components/SocialLoginButtons";
import { Seo } from "../../components/Seo";

type Tab = "student" | "teacher" | "parent";

const tabs: { key: Tab; labelKey: string }[] = [
  { key: "student", labelKey: "auth.register.tabStudent" },
  { key: "teacher", labelKey: "auth.register.tabTeacher" },
  { key: "parent", labelKey: "auth.register.tabParent" },
];

export function RegisterPage() {
  const { t } = useTranslation();
  const { registerStudent, registerTeacher, registerParent } = useAuth();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();

  const [tab, setTab] = useState<Tab>(() => {
    const requested = searchParams.get("tab");
    return requested === "teacher" || requested === "parent" ? requested : "student";
  });
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [phone, setPhone] = useState("");
  const [password, setPassword] = useState("");
  const [gradeId, setGradeId] = useState("");
  const [grades, setGrades] = useState<Grade[]>([]);
  const [governorateId, setGovernorateId] = useState("");
  const [governorates, setGovernorates] = useState<Governorate[]>([]);
  const [centerId, setCenterId] = useState("");
  const [centers, setCenters] = useState<Center[]>([]);
  // كود الإحالة بيتعبّى تلقائيًا لو المستخدم جاي من رابط مشاركة صاحبه (?ref=CODE)،
  // وبرضه بنسمح له يعدّله/يمسحه يدويًا لو حابب
  const [referralCode, setReferralCode] = useState(searchParams.get("ref") ?? "");
  const [error, setError] = useState<string | null>(null);
  const [agreedToTerms, setAgreedToTerms] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (tab === "student") {
      fetchGrades().then(setGrades).catch(() => setGrades([]));
      fetchGovernorates().then(setGovernorates).catch(() => setGovernorates([]));
    }
  }, [tab]);

  // كل ما المحافظة تتغيّر، بنجيب المراكز التابعة ليها بس، ولو المستخدم غيّر المحافظة
  // بعد ما كان مختار مركز من محافظة تانية، بنصفّر اختيار المركز عشان مايفضلش قيمة غلط
  useEffect(() => {
    if (!governorateId) {
      setCenters([]);
      setCenterId("");
      return;
    }
    fetchCenters(Number(governorateId))
      .then((data) => {
        setCenters(data);
        setCenterId((prev) => (data.some((c) => String(c.id) === prev) ? prev : ""));
      })
      .catch(() => setCenters([]));
  }, [governorateId]);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    if (!agreedToTerms) {
      setError(t("auth.register.agreeRequired"));
      return;
    }
    setIsSubmitting(true);
    try {
      if (tab === "student") {
        const result = await registerStudent({
          fullName,
          email: email || undefined,
          phone: phone || undefined,
          password,
          gradeId: Number(gradeId),
          governorateId: governorateId ? Number(governorateId) : undefined,
          centerId: centerId ? Number(centerId) : undefined,
          referralCode: referralCode.trim() || undefined,
        });
        navigate("/dashboard", { replace: true, state: { referralApplied: result.referralApplied } });
        return;
      } else if (tab === "teacher") {
        await registerTeacher({ fullName, email: email || undefined, phone: phone || undefined, password });
      } else {
        await registerParent({ fullName, email: email || undefined, phone: phone || undefined, password });
      }
      navigate("/dashboard", { replace: true });
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="mx-auto flex min-h-[80vh] max-w-md flex-col justify-center px-6 py-12">
      <Seo title={t("auth.register.title")} />
      <h1 className="mb-8 text-center font-display text-3xl font-black text-ink">
        <span className="highlight-mark">{t("auth.register.title")}</span>
      </h1>

      <div className="mb-6 grid grid-cols-3 gap-2 rounded-xl bg-ink/5 p-1">
        {tabs.map((tItem) => (
          <button
            key={tItem.key}
            type="button"
            onClick={() => setTab(tItem.key)}
            className={clsx(
              "rounded-lg py-2 text-sm font-bold transition-colors",
              tab === tItem.key ? "bg-surface text-ink shadow-sm" : "text-slate"
            )}
          >
            {t(tItem.labelKey)}
          </button>
        ))}
      </div>

      <Card className="p-6 sm:p-8">
        <form onSubmit={handleSubmit} className="flex flex-col gap-5">
          <Input
            label={t("auth.register.fullName")}
            name="fullName"
            value={fullName}
            onChange={(e) => setFullName(e.target.value)}
            required
          />
          <Input
            label={t("auth.register.email")}
            name="email"
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
          <PhoneInput label={t("auth.register.phone")} value={phone} onChange={setPhone} />
          <Input
            label={t("auth.register.password")}
            name="password"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
            minLength={8}
            autoComplete="new-password"
          />

          {tab === "student" && (
            <Select
              label={t("auth.register.grade")}
              name="gradeId"
              value={gradeId}
              onChange={(e) => setGradeId(e.target.value)}
              required
            >
              <option value="">{t("auth.register.chooseGrade")}</option>
              {grades.map((g) => (
                <option key={g.id} value={g.id}>
                  {g.name}
                </option>
              ))}
            </Select>
          )}

          {tab === "student" && (
            <Select
              label={t("auth.register.governorate")}
              name="governorateId"
              value={governorateId}
              onChange={(e) => setGovernorateId(e.target.value)}
              required
            >
              <option value="">{t("auth.register.chooseGovernorate")}</option>
              {governorates.map((g) => (
                <option key={g.id} value={g.id}>
                  {g.name}
                </option>
              ))}
            </Select>
          )}

          {tab === "student" && (
            <Select
              label={t("auth.register.center")}
              name="centerId"
              value={centerId}
              onChange={(e) => setCenterId(e.target.value)}
              disabled={!governorateId}
              required
            >
              <option value="">
                {governorateId ? t("auth.register.chooseCenter") : t("auth.register.chooseGovernorateFirst")}
              </option>
              {centers.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </Select>
          )}

          {tab === "student" && (
            <Input
              label={t("auth.register.referralCode")}
              name="referralCode"
              value={referralCode}
              onChange={(e) => setReferralCode(e.target.value)}
              placeholder="ABC12345"
            />
          )}

          {tab === "teacher" && (
            <p className="rounded-lg bg-marker/10 p-3 text-sm text-ink/80">{t("auth.register.teacherNotice")}</p>
          )}

          {error && <p className="text-sm text-clay">{error}</p>}

          <label className="flex items-start gap-2 text-sm text-ink/80">
            <input
              type="checkbox"
              checked={agreedToTerms}
              onChange={(e) => setAgreedToTerms(e.target.checked)}
              className="mt-0.5 h-4 w-4 shrink-0 rounded border-ink/20"
            />
            <span>
              {t("auth.register.agreePrefix")}{" "}
              <Link to="/terms" target="_blank" className="font-bold text-ink underline">
                {t("footer.termsOfService")}
              </Link>{" "}
              {t("auth.register.agreeAnd")}{" "}
              <Link to="/privacy-policy" target="_blank" className="font-bold text-ink underline">
                {t("footer.privacyPolicy")}
              </Link>
            </span>
          </label>

          <Button type="submit" isLoading={isSubmitting} className="mt-2">
            {t("auth.register.submit")}
          </Button>
        </form>

        {tab === "student" && (
          <>
            <div className="my-6 flex items-center gap-3 text-xs font-bold text-slate">
              <span className="h-px flex-1 bg-ink/10" />
              {t("auth.register.or")}
              <span className="h-px flex-1 bg-ink/10" />
            </div>
            <SocialLoginButtons />
          </>
        )}
      </Card>
    </div>
  );
}
