import { apiClient } from "./client";

// المساعد الدراسي بالذكاء الاصطناعي (بند 3.14 في وثيقة المتطلبات): محادثة تفاعلية + خطة مذاكرة
// مقترحة. المحادثة "بلا حالة" في السيرفر - إحنا اللي بنحتفظ بسجلها في الذاكرة (React state)
// ونبعته كامل مع كل رسالة جديدة (راجع الشرح في AskStudyAssistantCommand بالباك إند)
export interface ChatTurn {
  role: "user" | "assistant";
  content: string;
}

export interface AskStudyAssistantResponse {
  isAvailable: boolean;
  reply: string | null;
}

export async function askStudyAssistant(history: ChatTurn[], message: string, courseContext?: string) {
  const { data } = await apiClient.post<AskStudyAssistantResponse>("/studyassistant/ask", { history, message, courseContext });
  return data;
}

export interface StudyPlanResponse {
  isAvailable: boolean;
  overviewAr: string | null;
  focusAreasAr: string[];
  weeklyActionsAr: string[];
}

export async function generateStudyPlan() {
  const { data } = await apiClient.post<StudyPlanResponse>("/studyassistant/study-plan");
  return data;
}
