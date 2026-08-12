export interface MyCertificate {
  id: number;
  courseId: number;
  courseTitle: string;
  coverImageUrl: string | null;
  teacherName: string;
  issuedAt: string;
  certificateUrl: string | null;
}

export interface IssuedCertificate {
  id: number;
  studentId: number;
  studentName: string;
  issuedAt: string;
  certificateUrl: string | null;
}

export interface EligibleStudent {
  studentId: number;
  studentName: string;
}

export interface CourseCertificates {
  issued: IssuedCertificate[];
  eligibleStudents: EligibleStudent[];
}

export interface CertificateVerification {
  id: number;
  studentName: string;
  courseTitle: string;
  teacherName: string;
  issuedAt: string;
  certificateUrl: string | null;
}
