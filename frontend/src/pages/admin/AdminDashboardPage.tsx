import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import clsx from "clsx";
import { CheckCircle2, GraduationCap, Users, XCircle, BookOpen, Wallet, TrendingUp, Clock, ScrollText, FileText, Percent, CalendarCheck, Banknote, Download, RotateCcw, Sparkles } from "lucide-react";
import {
  approveParentLink,
  approveTeacher,
  fetchAiUsageSummary,
  fetchAuditLogs,
  fetchCoursesForReview,
  fetchDashboardStats,
  fetchPendingParentLinks,
  fetchPendingTeachers,
  fetchUsers,
  publishCourse,
  toggleUserActive,
} from "../../lib/api/admin";
import { confirmOfflinePayment, fetchAllPayments, fetchWithdrawRequests, processWithdraw, refundPayment } from "../../lib/api/payments";
import { getApiErrorMessage } from "../../lib/api/client";
import { downloadFile } from "../../lib/api/download";
import { useAuth } from "../../lib/auth/useAuth";
import type { AdminUser, AiUsageSummary, AuditLogItem, CourseForReview, DashboardStats, PendingParentLink, PendingTeacher } from "../../types/admin";
import type { AdminPaymentItem, PaymentStatus, WithdrawRequestItem, WithdrawStatus } from "../../types/payment";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Spinner } from "../../components/ui/Spinner";
import { Modal } from "../../components/ui/Modal";
import { Textarea } from "../../components/ui/Textarea";
import { ValueBarChart } from "../../components/charts/ValueBarChart";
import { AdminSettingsTab } from "./AdminSettingsTab";

type Tab = "overview" | "users" | "teachers" | "parentLinks" | "courses" | "payments" | "withdrawals" | "settings" | "auditLogs" | "aiUsage";

const tabs: { key: Tab; labelKey: string }[] = [
  { key: "overview", labelKey: "adminDashboard.tabOverview" },
  { key: "users", labelKey: "adminDashboard.tabUsers" },
  { key: "teachers", labelKey: "adminDashboard.tabTeacherRequests" },
  { key: "parentLinks", labelKey: "adminDashboard.tabParentLinks" },
  { key: "courses", labelKey: "adminDashboard.tabCourseReview" },
  { key: "payments", labelKey: "adminDashboard.tabPayments" },
  { key: "withdrawals", labelKey: "adminDashboard.tabWithdrawals" },
  { key: "aiUsage", labelKey: "adminDashboard.tabAiUsage" },
  { key: "settings", labelKey: "adminDashboard.tabSettings" },
];

function StatCard({ icon: Icon, label, value }: { icon: typeof Users; label: string; value: string | number }) {
  return (
    <Card className="p-5">
      <Icon className="h-6 w-6 text-marker-dark" />
      <p className="mt-3 font-display text-2xl font-black text-ink">{value}</p>
      <p className="text-sm text-slate">{label}</p>
    </Card>
  );
}

function OverviewTab() {
  const { t, i18n } = useTranslation();
  const [stats, setStats] = useState<DashboardStats | null>(null);

  useEffect(() => {
    fetchDashboardStats().then(setStats);
  }, []);

  if (!stats) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div>
      <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
        <StatCard icon={Users} label={t("adminDashboard.totalStudents")} value={stats.totalStudents} />
        <StatCard icon={GraduationCap} label={t("adminDashboard.totalTeachers")} value={stats.totalTeachers} />
        <StatCard icon={Clock} label={t("adminDashboard.pendingTeacherApprovals")} value={stats.pendingTeacherApprovals} />
        <StatCard icon={BookOpen} label={t("adminDashboard.totalCourses")} value={stats.totalCourses} />
        <StatCard icon={CheckCircle2} label={t("adminDashboard.publishedCourses")} value={stats.publishedCourses} />
        <StatCard icon={TrendingUp} label={t("adminDashboard.activeSubscriptions")} value={stats.activeSubscriptions} />
        <StatCard icon={Wallet} label={t("adminDashboard.revenueThisMonth")} value={t("common.egpAmount", { amount: stats.revenueThisMonth })} />
        <StatCard icon={Clock} label={t("adminDashboard.pendingWithdrawRequests")} value={stats.pendingWithdrawRequests} />
        <StatCard icon={Percent} label={t("adminDashboard.passRate")} value={stats.passRate !== null ? `${stats.passRate}%` : "-"} />
        <StatCard icon={CalendarCheck} label={t("adminDashboard.attendanceRate")} value={stats.attendanceRate !== null ? `${stats.attendanceRate}%` : "-"} />
      </div>

      {stats.revenueByDay.length > 0 && (
        <Card className="mt-6 p-5">
          <h3 className="mb-3 font-display text-lg font-bold text-ink">{t("adminDashboard.revenueLast30Days")}</h3>
          <ValueBarChart
            points={stats.revenueByDay.map((d) => ({
              label: new Date(d.date).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US", { day: "numeric", month: "short" }),
              value: d.amount,
            }))}
            valueFormatter={(v) => t("common.egpAmount", { amount: v.toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US") })}
          />
        </Card>
      )}

      {stats.topCourses.length > 0 && (
        <div className="mt-6">
          <h3 className="mb-3 font-display text-lg font-bold text-ink">{t("adminDashboard.topCourses")}</h3>
          <div className="space-y-2">
            {stats.topCourses.map((c, i) => (
              <Card key={c.courseId} className="flex flex-wrap items-center justify-between gap-3 p-4">
                <div className="flex items-center gap-3">
                  <span className="flex h-7 w-7 items-center justify-center rounded-full bg-marker/20 text-sm font-bold text-marker-dark">
                    {i + 1}
                  </span>
                  <div>
                    <p className="font-bold text-ink">{c.title}</p>
                    <p className="text-sm text-slate">{c.teacherName}</p>
                  </div>
                </div>
                <Badge tone="neutral">{t("adminDashboard.subscriptionsCount", { count: c.subscriptionsCount })}</Badge>
              </Card>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}

function UsersTab() {
  const { t } = useTranslation();
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [search, setSearch] = useState("");
  const [isLoading, setIsLoading] = useState(true);

  const load = () => {
    setIsLoading(true);
    fetchUsers(search || undefined)
      .then(setUsers)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, []); // eslint-disable-line react-hooks/exhaustive-deps

  const handleToggle = async (user: AdminUser) => {
    await toggleUserActive(user.id, !user.isActive);
    load();
  };

  return (
    <div>
      <form
        onSubmit={(e) => {
          e.preventDefault();
          load();
        }}
        className="mb-4 flex flex-col gap-2 sm:flex-row"
      >
        <Input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t("adminDashboard.searchPlaceholder")} className="flex-1" />
        <div className="flex gap-2">
          <Button type="submit" size="sm" className="flex-1 sm:flex-initial">
            {t("adminDashboard.search")}
          </Button>
          <Button
            type="button"
            size="sm"
            variant="ghost"
            className="flex-1 sm:flex-initial"
            onClick={() => downloadFile("/admin/users/export", { search: search || undefined }, `users-${Date.now()}.csv`)}
          >
            <Download className="h-4 w-4" />
            {t("adminDashboard.exportCsv")}
          </Button>
        </div>
      </form>

      {isLoading ? (
        <div className="flex justify-center py-20">
          <Spinner className="h-8 w-8" />
        </div>
      ) : (
        <div className="space-y-2">
          {users.map((user) => (
            <Card key={user.id} className="flex flex-col gap-3 p-4 sm:flex-row sm:items-center sm:justify-between">
              <div className="min-w-0">
                <p className="truncate font-bold text-ink">{user.fullName}</p>
                <p className="truncate text-sm text-slate">
                  {user.email ?? user.phone} · {user.roles.join(t("adminDashboard.listSeparator"))}
                </p>
              </div>
              <div className="flex items-center justify-between gap-3 sm:justify-end">
                <Badge tone={user.isActive ? "success" : "danger"}>{user.isActive ? t("adminDashboard.active") : t("adminDashboard.banned")}</Badge>
                <Button size="sm" variant={user.isActive ? "danger" : "secondary"} onClick={() => handleToggle(user)}>
                  {user.isActive ? t("adminDashboard.ban") : t("adminDashboard.activate")}
                </Button>
              </div>
            </Card>
          ))}
          {users.length === 0 && <p className="py-10 text-center text-slate">{t("adminDashboard.noResults")}</p>}
        </div>
      )}
    </div>
  );
}

function PendingTeachersTab() {
  const { t } = useTranslation();
  const [teachers, setTeachers] = useState<PendingTeacher[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  const load = () => {
    setIsLoading(true);
    fetchPendingTeachers()
      .then(setTeachers)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, []);

  const handleDecision = async (teacherId: number, approve: boolean) => {
    await approveTeacher(teacherId, approve);
    load();
  };

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="space-y-2">
      {teachers.map((teacher) => (
        <Card key={teacher.teacherId} className="flex flex-wrap items-center justify-between gap-3 p-4">
          <div>
            <p className="font-bold text-ink">{teacher.fullName}</p>
            <p className="text-sm text-slate">{teacher.email ?? teacher.phone}</p>
            {teacher.bio && <p className="mt-1 text-sm text-ink/70">{teacher.bio}</p>}
          </div>
          <div className="flex items-center gap-2">
            <Button size="sm" variant="ghost" onClick={() => handleDecision(teacher.teacherId, false)}>
              <XCircle className="h-4 w-4" />
              {t("adminDashboard.reject")}
            </Button>
            <Button size="sm" onClick={() => handleDecision(teacher.teacherId, true)}>
              <CheckCircle2 className="h-4 w-4" />
              {t("adminDashboard.approve")}
            </Button>
          </div>
        </Card>
      ))}
      {teachers.length === 0 && <p className="py-10 text-center text-slate">{t("adminDashboard.noPendingRequests")}</p>}
    </div>
  );
}

function PendingParentLinksTab() {
  const { t } = useTranslation();
  const [links, setLinks] = useState<PendingParentLink[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  const load = () => {
    setIsLoading(true);
    fetchPendingParentLinks()
      .then(setLinks)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, []);

  const handleDecision = async (linkId: number, approve: boolean) => {
    await approveParentLink(linkId, approve);
    load();
  };

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="space-y-2">
      {links.map((l) => (
        <Card key={l.linkId} className="flex flex-wrap items-center justify-between gap-3 p-4">
          <p className="text-ink">
            {t("adminDashboard.linkRequestText", { parent: l.parentName, student: l.studentName })}
          </p>
          <div className="flex items-center gap-2">
            <Button size="sm" variant="ghost" onClick={() => handleDecision(l.linkId, false)}>
              <XCircle className="h-4 w-4" />
              {t("adminDashboard.reject")}
            </Button>
            <Button size="sm" onClick={() => handleDecision(l.linkId, true)}>
              <CheckCircle2 className="h-4 w-4" />
              {t("adminDashboard.approveLink")}
            </Button>
          </div>
        </Card>
      ))}
      {links.length === 0 && <p className="py-10 text-center text-slate">{t("adminDashboard.noPendingRequests")}</p>}
    </div>
  );
}

function CoursesReviewTab() {
  const { t } = useTranslation();
  const [courses, setCourses] = useState<CourseForReview[]>([]);
  const [pendingOnly, setPendingOnly] = useState(true);
  const [isLoading, setIsLoading] = useState(true);

  const load = () => {
    setIsLoading(true);
    fetchCoursesForReview(pendingOnly)
      .then(setCourses)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, [pendingOnly]); // eslint-disable-line react-hooks/exhaustive-deps

  const handlePublish = async (courseId: number, publish: boolean) => {
    await publishCourse(courseId, publish);
    load();
  };

  return (
    <div>
      <div className="mb-4 flex items-center gap-2">
        <Button size="sm" variant={pendingOnly ? "primary" : "ghost"} onClick={() => setPendingOnly(true)}>
          {t("adminDashboard.underReview")}
        </Button>
        <Button size="sm" variant={!pendingOnly ? "primary" : "ghost"} onClick={() => setPendingOnly(false)}>
          {t("adminDashboard.allCourses")}
        </Button>
      </div>

      {isLoading ? (
        <div className="flex justify-center py-20">
          <Spinner className="h-8 w-8" />
        </div>
      ) : courses.length === 0 ? (
        <Card className="p-10 text-center">
          <FileText className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">
            {pendingOnly ? t("adminDashboard.noCoursesUnderReview") : t("adminDashboard.noCoursesYet")}
          </p>
        </Card>
      ) : (
        <div className="space-y-2">
          {courses.map((c) => (
            <Card key={c.id} className="flex flex-wrap items-center justify-between gap-4 p-4">
              <div className="min-w-0">
                <p className="truncate font-bold text-ink">{c.title}</p>
                <p className="text-sm text-slate">
                  {c.teacherName} · {c.subjectName} · {c.gradeName} · {t("teacherCourses.lessonsCount", { count: c.lessonsCount })}
                </p>
              </div>
              <div className="flex shrink-0 items-center gap-2">
                <Badge tone={c.isPublished ? "success" : "neutral"}>
                  {c.isPublished ? t("teacherCourses.published") : t("teacherCourses.underReview")}
                </Badge>
                {c.isPublished ? (
                  <Button size="sm" variant="ghost" onClick={() => handlePublish(c.id, false)}>
                    <XCircle className="h-4 w-4" />
                    {t("adminDashboard.unpublish")}
                  </Button>
                ) : (
                  <Button size="sm" onClick={() => handlePublish(c.id, true)}>
                    <CheckCircle2 className="h-4 w-4" />
                    {t("adminDashboard.approveAndPublish")}
                  </Button>
                )}
              </div>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}

function PaymentsTab() {
  const { t, i18n } = useTranslation();
  const [payments, setPayments] = useState<AdminPaymentItem[]>([]);
  const [statusFilter, setStatusFilter] = useState<PaymentStatus | "">("Pending");
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [processingId, setProcessingId] = useState<number | null>(null);

  // مودال تأكيد التحويل البنكي (يدوي) - محتاج ملاحظة/مرجع قبل التأكيد أو الرفض
  const [offlineTarget, setOfflineTarget] = useState<AdminPaymentItem | null>(null);
  const [referenceNote, setReferenceNote] = useState("");

  // مودال الاسترجاع - محتاج سبب إجباري
  const [refundTarget, setRefundTarget] = useState<AdminPaymentItem | null>(null);
  const [refundReason, setRefundReason] = useState("");

  const paymentStatusTones: Record<PaymentStatus, "neutral" | "success" | "warning" | "danger"> = {
    Pending: "warning",
    Success: "success",
    Failed: "danger",
    Refunded: "neutral",
  };

  const formatMoney = (value: number) => t("common.egpAmount", { amount: value.toLocaleString(undefined, { maximumFractionDigits: 2 }) });
  const formatDate = (value: string) =>
    new Date(value).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US", { year: "numeric", month: "long", day: "numeric" });

  const load = () => {
    setIsLoading(true);
    setError(null);
    fetchAllPayments(statusFilter || undefined)
      .then(setPayments)
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoading(false));
  };

  useEffect(load, [statusFilter]);

  const handleOfflineConfirm = async (success: boolean) => {
    if (!offlineTarget || !referenceNote.trim()) return;
    setProcessingId(offlineTarget.id);
    setError(null);
    try {
      await confirmOfflinePayment(offlineTarget.id, referenceNote.trim(), success);
      setOfflineTarget(null);
      setReferenceNote("");
      load();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setProcessingId(null);
    }
  };

  const handleRefund = async () => {
    if (!refundTarget || !refundReason.trim()) return;
    setProcessingId(refundTarget.id);
    setError(null);
    try {
      await refundPayment(refundTarget.id, refundReason.trim());
      setRefundTarget(null);
      setRefundReason("");
      load();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setProcessingId(null);
    }
  };

  return (
    <div>
      <div className="mb-4 max-w-xs">
        <Select
          label={t("adminDashboard.filterByStatus")} name="filterByStatus"
          value={statusFilter}
          onChange={(e) => setStatusFilter(e.target.value as PaymentStatus | "")}
        >
          <option value="">{t("adminDashboard.allStatuses")}</option>
          <option value="Pending">{t("paymentStatuses.Pending")}</option>
          <option value="Success">{t("paymentStatuses.Success")}</option>
          <option value="Failed">{t("paymentStatuses.Failed")}</option>
          <option value="Refunded">{t("paymentStatuses.Refunded")}</option>
        </Select>
      </div>

      {error && <p className="mb-4 rounded-lg bg-clay-light px-4 py-2.5 text-sm font-bold text-clay">{error}</p>}

      {isLoading ? (
        <div className="flex justify-center py-20">
          <Spinner className="h-8 w-8" />
        </div>
      ) : (
        <div className="space-y-2">
          {payments.map((p) => (
            <Card key={p.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
              <div>
                <div className="flex items-center gap-2">
                  <p className="font-bold text-ink">{p.studentName}</p>
                  <Badge tone={paymentStatusTones[p.status]}>{t(`paymentStatuses.${p.status}`)}</Badge>
                </div>
                <p className="mt-1 text-sm text-slate">
                  {p.courseTitle ?? "-"} · {formatMoney(p.amount)} · {t(`paymentMethods.${p.method}`)} · {formatDate(p.createdAt)}
                </p>
                {p.status === "Refunded" && p.refundReason && (
                  <p className="mt-1 text-sm text-clay">{t("adminDashboard.refundReasonLabel")}: {p.refundReason}</p>
                )}
              </div>

              <div className="flex items-center gap-2">
                {p.status === "Pending" && p.method === "BankTransfer" && (
                  <Button size="sm" onClick={() => setOfflineTarget(p)}>
                    <CheckCircle2 className="h-4 w-4" />
                    {t("adminDashboard.confirmTransfer")}
                  </Button>
                )}
                {p.status === "Success" && (
                  <Button size="sm" variant="ghost" onClick={() => setRefundTarget(p)}>
                    <RotateCcw className="h-4 w-4" />
                    {t("adminDashboard.refund")}
                  </Button>
                )}
              </div>
            </Card>
          ))}
          {payments.length === 0 && <p className="py-10 text-center text-slate">{t("adminDashboard.noMatchingPayments")}</p>}
        </div>
      )}

      {offlineTarget && (
        <Modal title={t("adminDashboard.confirmTransfer")} onClose={() => setOfflineTarget(null)}>
          <div className="space-y-4">
            <p className="text-sm text-slate">
              {offlineTarget.studentName} · {formatMoney(offlineTarget.amount)}
            </p>
            <Textarea
              label={t("adminDashboard.referenceNoteLabel")} name="referenceNoteLabel"
              placeholder={t("adminDashboard.referenceNotePlaceholder")}
              value={referenceNote}
              onChange={(e) => setReferenceNote(e.target.value)}
            />
            <div className="flex justify-end gap-2">
              <Button
                variant="ghost"
                isLoading={processingId === offlineTarget.id}
                disabled={!referenceNote.trim()}
                onClick={() => handleOfflineConfirm(false)}
              >
                <XCircle className="h-4 w-4" />
                {t("adminDashboard.reject")}
              </Button>
              <Button isLoading={processingId === offlineTarget.id} disabled={!referenceNote.trim()} onClick={() => handleOfflineConfirm(true)}>
                <CheckCircle2 className="h-4 w-4" />
                {t("adminDashboard.approveLink")}
              </Button>
            </div>
          </div>
        </Modal>
      )}

      {refundTarget && (
        <Modal title={t("adminDashboard.refund")} onClose={() => setRefundTarget(null)}>
          <div className="space-y-4">
            <p className="text-sm text-slate">
              {refundTarget.studentName} · {formatMoney(refundTarget.amount)}
            </p>
            <Textarea
              label={t("adminDashboard.refundReasonLabel")} name="refundReasonLabel"
              placeholder={t("adminDashboard.refundReasonPlaceholder")}
              value={refundReason}
              onChange={(e) => setRefundReason(e.target.value)}
            />
            <div className="flex justify-end gap-2">
              <Button variant="ghost" onClick={() => setRefundTarget(null)}>
                {t("common.cancel")}
              </Button>
              <Button isLoading={processingId === refundTarget.id} disabled={!refundReason.trim()} onClick={handleRefund}>
                <RotateCcw className="h-4 w-4" />
                {t("adminDashboard.confirmRefundButton")}
              </Button>
            </div>
          </div>
        </Modal>
      )}
    </div>
  );
}

function WithdrawalsTab() {
  const { t, i18n } = useTranslation();
  const [requests, setRequests] = useState<WithdrawRequestItem[]>([]);
  const [statusFilter, setStatusFilter] = useState<WithdrawStatus | "">("Pending");
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [processingId, setProcessingId] = useState<number | null>(null);

  const withdrawStatusTones: Record<WithdrawStatus, "neutral" | "success" | "warning" | "danger"> = {
    Pending: "warning",
    Approved: "success",
    Rejected: "danger",
    Paid: "success",
  };

  const formatMoney = (value: number) => t("common.egpAmount", { amount: value.toLocaleString(undefined, { maximumFractionDigits: 2 }) });

  const load = () => {
    setIsLoading(true);
    setError(null);
    fetchWithdrawRequests(statusFilter || undefined)
      .then(setRequests)
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoading(false));
  };

  useEffect(load, [statusFilter]);

  const handleProcess = async (id: number, newStatus: WithdrawStatus) => {
    setProcessingId(id);
    setError(null);
    try {
      await processWithdraw(id, newStatus);
      load();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setProcessingId(null);
    }
  };

  return (
    <div>
      <div className="mb-4 flex items-end justify-between gap-4">
        <div className="max-w-xs flex-1">
          <Select
            label={t("adminDashboard.filterByStatus")} name="filterByStatus2"
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value as WithdrawStatus | "")}
          >
            <option value="">{t("adminDashboard.allStatuses")}</option>
            <option value="Pending">{t("withdrawStatuses.Pending")}</option>
            <option value="Approved">{t("withdrawStatuses.Approved")}</option>
            <option value="Rejected">{t("withdrawStatuses.Rejected")}</option>
            <option value="Paid">{t("withdrawStatuses.Paid")}</option>
          </Select>
        </div>
        <Button
          type="button"
          size="sm"
          variant="ghost"
          onClick={() => downloadFile("/payments/withdrawals/export", { status: statusFilter || undefined }, `withdrawals-${Date.now()}.csv`)}
        >
          <Download className="h-4 w-4" />
          {t("adminDashboard.exportCsv")}
        </Button>
      </div>

      {error && <p className="mb-4 rounded-lg bg-clay-light px-4 py-2.5 text-sm font-bold text-clay">{error}</p>}

      {isLoading ? (
        <div className="flex justify-center py-20">
          <Spinner className="h-8 w-8" />
        </div>
      ) : (
        <div className="space-y-2">
          {requests.map((r) => (
            <Card key={r.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
              <div>
                <div className="flex items-center gap-2">
                  <p className="font-bold text-ink">{r.teacherName}</p>
                  <Badge tone={withdrawStatusTones[r.status]}>{t(`withdrawStatuses.${r.status}`)}</Badge>
                </div>
                <p className="mt-1 text-sm text-slate">
                  {formatMoney(r.amount)} · {r.method ?? "-"} ·{" "}
                  {new Date(r.requestedAt).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US", { year: "numeric", month: "long", day: "numeric" })}
                </p>
              </div>

              {r.status === "Pending" && (
                <div className="flex items-center gap-2">
                  <Button
                    size="sm"
                    variant="ghost"
                    isLoading={processingId === r.id}
                    onClick={() => handleProcess(r.id, "Rejected")}
                  >
                    <XCircle className="h-4 w-4" />
                    {t("adminDashboard.reject")}
                  </Button>
                  <Button size="sm" isLoading={processingId === r.id} onClick={() => handleProcess(r.id, "Approved")}>
                    <CheckCircle2 className="h-4 w-4" />
                    {t("adminDashboard.approveLink")}
                  </Button>
                </div>
              )}

              {r.status === "Approved" && (
                <Button size="sm" isLoading={processingId === r.id} onClick={() => handleProcess(r.id, "Paid")}>
                  <Banknote className="h-4 w-4" />
                  {t("adminDashboard.markAsPaid")}
                </Button>
              )}
            </Card>
          ))}
          {requests.length === 0 && <p className="py-10 text-center text-slate">{t("adminDashboard.noMatchingWithdrawals")}</p>}
        </div>
      )}
    </div>
  );
}

function AiUsageTab() {
  const { t } = useTranslation();
  const [summary, setSummary] = useState<AiUsageSummary | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchAiUsageSummary()
      .then(setSummary)
      .finally(() => setIsLoading(false));
  }, []);

  if (isLoading || !summary) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  const featureLabels: Record<string, string> = {
    GenerateExamQuestions: t("adminDashboard.aiFeatureGenerateExamQuestions"),
    SummarizeLesson: t("adminDashboard.aiFeatureSummarizeLesson"),
    StudyAssistantChat: t("adminDashboard.aiFeatureStudyAssistantChat"),
    StudyPlan: t("adminDashboard.aiFeatureStudyPlan"),
  };

  return (
    <div>
      <p className="mb-4 text-sm text-slate">{t("adminDashboard.aiUsageHint", { days: 30 })}</p>

      <div className="grid grid-cols-2 gap-4 sm:grid-cols-3">
        <StatCard icon={CheckCircle2} label={t("adminDashboard.aiUsageSuccessfulCalls")} value={summary.totalSuccessfulCalls} />
        <StatCard icon={XCircle} label={t("adminDashboard.aiUsageFailedCalls")} value={summary.totalFailedOrUnavailableCalls} />
        <StatCard icon={Wallet} label={t("adminDashboard.aiUsageEstimatedCost")} value={`$${summary.totalEstimatedCostUsd.toFixed(2)}`} />
      </div>

      <p className="mt-4 text-xs text-slate">{t("adminDashboard.aiUsageCostDisclaimer")}</p>

      <div className="mt-6 space-y-2">
        {summary.byFeature.map((f) => (
          <Card key={f.featureKey} className="flex flex-wrap items-center justify-between gap-3 p-4">
            <div className="flex items-center gap-3">
              <Sparkles className="h-4 w-4 text-marker-dark" />
              <p className="font-bold text-ink">{featureLabels[f.featureKey] ?? f.featureKey}</p>
            </div>
            <div className="flex items-center gap-4 text-sm">
              <span className="text-pine">{t("adminDashboard.aiUsageSuccessCount", { count: f.successfulCalls })}</span>
              {f.failedOrUnavailableCalls > 0 && (
                <span className="text-clay">{t("adminDashboard.aiUsageFailedCount", { count: f.failedOrUnavailableCalls })}</span>
              )}
              <span className="font-bold text-ink">${f.estimatedCostUsd.toFixed(2)}</span>
            </div>
          </Card>
        ))}
      </div>
    </div>
  );
}

function AuditLogsTab() {
  const { t, i18n } = useTranslation();
  const [logs, setLogs] = useState<AuditLogItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchAuditLogs()
      .then(setLogs)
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
    <div className="space-y-2">
      {logs.map((log) => (
        <Card key={log.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
          <div className="flex items-center gap-3">
            <ScrollText className="h-4 w-4 text-slate" />
            <div>
              <p className="font-bold text-ink">{log.action}</p>
              {log.entityName && (
                <p className="text-sm text-slate">
                  {log.entityName} #{log.entityId}
                </p>
              )}
            </div>
          </div>
          <span className="text-sm text-slate">{new Date(log.createdAt).toLocaleString(i18n.language === "ar" ? "ar-EG" : "en-US")}</span>
        </Card>
      ))}
      {logs.length === 0 && <p className="py-10 text-center text-slate">{t("adminDashboard.noLogs")}</p>}
    </div>
  );
}

export function AdminDashboardPage() {
  const { t } = useTranslation();
  const { user } = useAuth();
  const isSuperAdmin = user?.roles.includes("SuperAdmin");
  const [tab, setTab] = useState<Tab>("overview");

  const visibleTabs = isSuperAdmin ? [...tabs, { key: "auditLogs" as const, labelKey: "adminDashboard.tabAuditLog" }] : tabs;

  return (
    <div className="mx-auto max-w-5xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("sidebar.adminPanel")}</h1>

      <div className="mt-6 mb-6 flex gap-2 overflow-x-auto scroll-fade-x border-b border-ink/10">
        {visibleTabs.map((tabItem) => (
          <button
            key={tabItem.key}
            onClick={() => setTab(tabItem.key)}
            className={clsx(
              "shrink-0 whitespace-nowrap px-4 py-2.5 text-sm font-bold border-b-2 -mb-px transition-colors",
              tab === tabItem.key ? "border-marker text-ink" : "border-transparent text-slate hover:text-ink"
            )}
          >
            {t(tabItem.labelKey)}
          </button>
        ))}
      </div>

      {tab === "overview" && <OverviewTab />}
      {tab === "users" && <UsersTab />}
      {tab === "teachers" && <PendingTeachersTab />}
      {tab === "parentLinks" && <PendingParentLinksTab />}
      {tab === "courses" && <CoursesReviewTab />}
      {tab === "payments" && <PaymentsTab />}
      {tab === "withdrawals" && <WithdrawalsTab />}
      {tab === "aiUsage" && <AiUsageTab />}
      {tab === "settings" && <AdminSettingsTab />}
      {tab === "auditLogs" && <AuditLogsTab />}
    </div>
  );
}
