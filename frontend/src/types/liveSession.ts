export type LiveSessionStatus = "Scheduled" | "Live" | "Ended" | "Cancelled";

export interface CourseLiveSession {
  id: number;
  title: string;
  provider: string;
  scheduledAt: string;
  durationMinutes: number | null;
  status: LiveSessionStatus;
  recordingUrl: string | null;
}

export interface CreateLiveSessionPayload {
  courseId: number;
  title: string;
  provider: string;
  meetingUrl?: string;
  scheduledAt: string;
  durationMinutes?: number;
}
