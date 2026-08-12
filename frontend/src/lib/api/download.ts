import { apiClient } from "./client";

// بتنزّل أي ملف (زي تصدير CSV) عن طريق apiClient نفسه (عشان هيدر التوثيق Authorization
// يتبعت تلقائيًا زي أي نداء API عادي - رابط <a href> عادي مش هيقدر يبعته)، وبعدين بتحوّل
// الرد لـ Blob وتشغّل تنزيله في المتصفح مباشرة
export async function downloadFile(url: string, params: Record<string, unknown> | undefined, filename: string) {
  const response = await apiClient.get<Blob>(url, { params, responseType: "blob" });
  const objectUrl = window.URL.createObjectURL(new Blob([response.data]));
  const link = document.createElement("a");
  link.href = objectUrl;
  link.download = filename;
  document.body.appendChild(link);
  link.click();
  link.remove();
  window.URL.revokeObjectURL(objectUrl);
}
