export type LinkStatus = "Pending" | "Approved" | "Rejected";

export interface LinkedStudent {
  studentId: number;
  studentName: string;
  gradeName: string;
  status: LinkStatus;
}
