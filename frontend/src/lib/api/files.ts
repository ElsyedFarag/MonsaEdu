import { apiClient } from "./client";

export type UploadPurpose = "course-cover" | "profile-image" | "lesson-video" | "lesson-file" | "assignment-submission" | "exam-answer";

export async function uploadFile(purpose: UploadPurpose, file: File, onProgress?: (percent: number) => void) {
  const form = new FormData();
  form.append("purpose", purpose);
  form.append("file", file);

  const { data } = await apiClient.post<{ url: string }>("/files/upload", form, {
    onUploadProgress: (event) => {
      if (onProgress && event.total) {
        onProgress(Math.round((event.loaded / event.total) * 100));
      }
    },
  });

  return data.url;
}
