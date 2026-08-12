export type AttendanceStatus = "Present" | "Absent" | "Late";

export interface RosterEntry {
  studentId: number;
  studentName: string;
  status: AttendanceStatus | null;
  joinedAt: string | null;
}

export interface AttendanceRecord {
  id: number;
  courseTitle: string;
  sessionTitle: string | null;
  recordedAt: string;
  status: AttendanceStatus;
}
