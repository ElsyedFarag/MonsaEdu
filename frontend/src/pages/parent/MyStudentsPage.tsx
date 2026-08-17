import { type FormEvent, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { BarChart3, CalendarCheck, Plus, Users } from "lucide-react";
import { fetchMyStudents, requestStudentLink } from "../../lib/api/parents";
import { fetchChildAttendance } from "../../lib/api/attendance";
import { fetchChildLearningAnalytics } from "../../lib/api/analytics";
import { getApiErrorMessage } from "../../lib/api/client";
import type { LinkedStudent } from "../../types/parent";
import type { AttendanceRecord, AttendanceStatus } from "../../types/attendance";
import type { LearningAnalytics } from "../../types/analytics";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Modal } from "../../components/ui/Modal";
import { Spinner } from "../../components/ui/Spinner";
import { LearningAnalyticsView } from "../../components/analytics/LearningAnalyticsView";

const statusTone = { Pending: "warning", Approved: "success", Rejected: "danger" } as const;
const attendanceStatusTone: Record<AttendanceStatus, "success" | "warning" | "danger"> = { Present: "success", Late: "warning", Absent: "danger" };

function ChildAttendanceModal({ studentId, studentName, onClose }: { studentId: number; studentName: string; onClose: () => void }) {
  const { t, i18n } = useTranslation();
  const [records, setRecords] = useState<AttendanceRecord[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  const attendanceStatusLabel: Record<AttendanceStatus, string> = {
    Present: t("myAttendance.present"),
    Late: t("myAttendance.late"),
    Absent: t("myAttendance.absent"),
  };

  useEffect(() => {
    fetchChildAttendance(studentId)
      .then(setRecords)
      .finally(() => setIsLoading(false));
  }, [studentId]);

  return (
    <Modal title={t("myStudents.attendanceRecordTitle", { name: studentName })} onClose={onClose}>
      {isLoading ? (
        <div className="flex justify-center py-10">
          <Spinner className="h-6 w-6" />
        </div>
      ) : records.length === 0 ? (
        <p className="py-6 text-center text-slate">{t("myStudents.noAttendanceRecord")}</p>
      ) : (
        <div className="max-h-96 space-y-2 overflow-y-auto">
          {records.map((r) => (
            <div key={r.id} className="flex items-center justify-between rounded-lg bg-ink/5 p-3">
              <div>
                <p className="font-bold text-ink">{r.courseTitle}</p>
                <p className="text-xs text-slate">
                  {r.sessionTitle ?? t("myStudents.liveSession")} · {new Date(r.recordedAt).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US")}
                </p>
              </div>
              <Badge tone={attendanceStatusTone[r.status]}>{attendanceStatusLabel[r.status]}</Badge>
            </div>
          ))}
        </div>
      )}
    </Modal>
  );
}

function ChildAnalyticsModal({ studentId, studentName, onClose }: { studentId: number; studentName: string; onClose: () => void }) {
  const { t } = useTranslation();
  const [data, setData] = useState<LearningAnalytics | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchChildLearningAnalytics(studentId)
      .then(setData)
      .finally(() => setIsLoading(false));
  }, [studentId]);

  return (
    <Modal title={t("myStudents.analyticsTitle", { name: studentName })} onClose={onClose}>
      {isLoading || !data ? (
        <div className="flex justify-center py-10">
          <Spinner className="h-6 w-6" />
        </div>
      ) : (
        <LearningAnalyticsView data={data} />
      )}
    </Modal>
  );
}

function RequestLinkModal({ onClose, onCreated }: { onClose: () => void; onCreated: () => void }) {
  const { t } = useTranslation();
  const [phone, setPhone] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await requestStudentLink(phone);
      onCreated();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal title={t("myStudents.linkChildTitle")} onClose={onClose}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <Input
          label={t("myStudents.studentPhoneLabel")} name="studentPhoneLabel"
          value={phone}
          onChange={(e) => setPhone(e.target.value)}
          required
          placeholder="01xxxxxxxxx"
        />
        <p className="text-sm text-slate">{t("myStudents.linkRequestNote")}</p>
        {error && <p className="text-sm text-clay">{error}</p>}
        <Button type="submit" isLoading={isSubmitting}>
          {t("myStudents.sendLinkRequest")}
        </Button>
      </form>
    </Modal>
  );
}

export function MyStudentsPage() {
  const { t } = useTranslation();
  const [students, setStudents] = useState<LinkedStudent[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [showModal, setShowModal] = useState(false);
  const [attendanceChild, setAttendanceChild] = useState<LinkedStudent | null>(null);
  const [analyticsChild, setAnalyticsChild] = useState<LinkedStudent | null>(null);

  const statusLabel = {
    Pending: t("myStudents.statusPending"),
    Approved: t("myStudents.statusApproved"),
    Rejected: t("myStudents.statusRejected"),
  } as const;

  const load = () => {
    setIsLoading(true);
    fetchMyStudents()
      .then(setStudents)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, []);

  return (
    <div className="mx-auto max-w-3xl">
      <div className="mb-6 flex items-center justify-between">
        <h1 className="font-display text-2xl font-extrabold text-ink">{t("sidebar.myStudents")}</h1>
        <Button size="sm" onClick={() => setShowModal(true)}>
          <Plus className="h-4 w-4" />
          {t("myStudents.linkNewChild")}
        </Button>
      </div>

      {isLoading ? (
        <div className="flex justify-center py-20">
          <Spinner className="h-8 w-8" />
        </div>
      ) : students.length === 0 ? (
        <Card className="p-10 text-center">
          <Users className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("myStudents.empty")}</p>
        </Card>
      ) : (
        <div className="space-y-3">
          {students.map((s) => (
            <Card key={s.studentId} className="flex flex-wrap items-center justify-between gap-3 p-5">
              <div>
                <h3 className="font-display text-lg font-bold text-ink">{s.studentName}</h3>
                <p className="mt-1 text-sm text-slate">{s.gradeName}</p>
              </div>
              <div className="flex items-center gap-2">
                {s.status === "Approved" && (
                  <>
                    <Button size="sm" variant="ghost" onClick={() => setAnalyticsChild(s)}>
                      <BarChart3 className="h-4 w-4" />
                      {t("myStudents.analytics")}
                    </Button>
                    <Button size="sm" variant="ghost" onClick={() => setAttendanceChild(s)}>
                      <CalendarCheck className="h-4 w-4" />
                      {t("myStudents.attendance")}
                    </Button>
                  </>
                )}
                <Badge tone={statusTone[s.status]}>{statusLabel[s.status]}</Badge>
              </div>
            </Card>
          ))}
        </div>
      )}

      {showModal && <RequestLinkModal onClose={() => setShowModal(false)} onCreated={load} />}
      {attendanceChild && (
        <ChildAttendanceModal
          studentId={attendanceChild.studentId}
          studentName={attendanceChild.studentName}
          onClose={() => setAttendanceChild(null)}
        />
      )}
      {analyticsChild && (
        <ChildAnalyticsModal
          studentId={analyticsChild.studentId}
          studentName={analyticsChild.studentName}
          onClose={() => setAnalyticsChild(null)}
        />
      )}
    </div>
  );
}
