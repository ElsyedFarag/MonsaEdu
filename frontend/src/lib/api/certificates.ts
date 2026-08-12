import { apiClient } from "./client";
import type { CertificateVerification, CourseCertificates, MyCertificate } from "../../types/certificate";

export async function fetchMyCertificates() {
  const { data } = await apiClient.get<MyCertificate[]>("/certificates/mine");
  return data;
}

export async function fetchCourseCertificates(courseId: number) {
  const { data } = await apiClient.get<CourseCertificates>(`/certificates/course/${courseId}`);
  return data;
}

export async function issueCertificate(payload: { courseId: number; studentId: number; certificateUrl?: string }) {
  const { data } = await apiClient.post<number>("/certificates", payload);
  return data;
}

export async function revokeCertificate(certificateId: number) {
  await apiClient.delete(`/certificates/${certificateId}`);
}

export async function fetchCertificateVerification(certificateId: number) {
  const { data } = await apiClient.get<CertificateVerification>(`/certificates/${certificateId}`);
  return data;
}
