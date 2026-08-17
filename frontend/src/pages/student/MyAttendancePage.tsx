import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { CalendarCheck } from "lucide-react";
import { fetchMyAttendance } from "../../lib/api/attendance";
import type { AttendanceRecord, AttendanceStatus } from "../../types/attendance";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Spinner } from "../../components/ui/Spinner";

const statusTones: Record<AttendanceStatus, "success" | "warning" | "danger"> = { Present: "success", Late: "warning", Absent: "danger" };

export function MyAttendancePage() {
  const { t, i18n } = useTranslation();
  const [records, setRecords] = useState<AttendanceRecord[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  const statusLabels: Record<AttendanceStatus, string> = {
    Present: t("myAttendance.present"),
    Late: t("myAttendance.late"),
    Absent: t("myAttendance.absent"),
  };

  useEffect(() => {
    fetchMyAttendance()
      .then(setRecords)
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
    <div className="mx-auto max-w-2xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("myAttendance.title")}</h1>

      {records.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <CalendarCheck className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("myAttendance.noRecords")}</p>
        </Card>
      ) : (
        <div className="mt-6 space-y-2">
          {records.map((r) => (
            <Card key={r.id} className="flex flex-wrap items-center justify-between gap-3 p-4">
              <div>
                <p className="font-bold text-ink">{r.courseTitle}</p>
                <p className="text-sm text-slate">
                  {r.sessionTitle ?? t("myAttendance.liveSession")} ·{" "}
                  {new Date(r.recordedAt).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US")}
                </p>
              </div>
              <Badge tone={statusTones[r.status]}>{statusLabels[r.status]}</Badge>
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
