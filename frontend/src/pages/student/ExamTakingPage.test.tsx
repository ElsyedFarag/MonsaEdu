import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { ExamTakingPage } from "./ExamTakingPage";
import "../../lib/i18n/i18n";

vi.mock("../../lib/api/exams", () => ({
  startExamAttempt: vi.fn(),
  submitExamAttempt: vi.fn(),
  recordExamViolation: vi.fn(),
}));
vi.mock("../../lib/api/client", () => ({
  getApiErrorMessage: vi.fn(() => "حدث خطأ غير متوقع. حاول مرة أخرى."),
}));

const mockNavigate = vi.fn();
vi.mock("react-router-dom", async (importOriginal) => {
  const actual = await importOriginal<typeof import("react-router-dom")>();
  return { ...actual, useNavigate: () => mockNavigate };
});

// امتحان فيه 3 أسئلة MCQ - كفاية عشان نتحقق من سلوك إعادة الرندر من غير ما نعقّد الاختبار.
// ملحوظة: بنستخدم Timers حقيقية (مش vi.useFakeTimers) عمدًا في الاختبارات دي - محاولة استخدام
// Fake Timers هنا بتتعارض مع آلية polling الداخلية بتاعة findBy/waitFor في testing-library
// (بتعتمد على setTimeout حقيقي)، فبدل ما نعقّد الاختبار بمزامنة الاتنين، بننتظر ثانية أو
// اتنين فعليًا - تكلفة زمنية بسيطة جدًا مقابل اختبار أبسط وأوثق.
function buildAttempt(remainingSeconds: number) {
  return {
    attemptId: 1,
    durationMinutes: 30,
    startedAt: new Date().toISOString(),
    remainingSeconds,
    questions: [1, 2, 3].map((i) => ({
      questionId: i,
      questionText: `سؤال رقم ${i}`,
      questionType: "MCQ" as const,
      marks: 5,
      choices: [
        { id: i * 10 + 1, choiceText: "اختيار أ" },
        { id: i * 10 + 2, choiceText: "اختيار ب" },
      ],
    })),
  };
}

describe("ExamTakingPage - إصلاح أداء عدّاد الوقت", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("تحديث العدّاد كل ثانية بيغيّر وقت العرض بس، ومابيمسحش إجابة سؤال تم اختياره", async () => {
    const { startExamAttempt } = await import("../../lib/api/exams");
    vi.mocked(startExamAttempt).mockResolvedValue(buildAttempt(120));

    const user = userEvent.setup();
    render(
      <MemoryRouter initialEntries={["/exams/9/take"]}>
        <Routes>
          <Route path="/exams/:examId/take" element={<ExamTakingPage />} />
        </Routes>
      </MemoryRouter>
    );
    await screen.findByText(/سؤال رقم 1/);

    // نجاوب على السؤال الأول
    const firstChoice = screen.getAllByRole("radio")[0];
    await user.click(firstChoice);
    expect(firstChoice).toBeChecked();

    const initialTimerText = screen.getByText("02:00");
    expect(initialTimerText).toBeInTheDocument();

    // ننتظر أكتر من ثانية فعليًا عشان العدّاد يتحدّث مرة واحدة على الأقل
    await waitFor(() => expect(screen.queryByText("02:00")).not.toBeInTheDocument(), { timeout: 3000 });

    // الأهم: الإجابة اللي اخترناها لسه محفوظة، وباقي الأسئلة لسه ظاهرة - يعني تحديث العدّاد
    // مامسحش ولا أثّر على حالة باقي الصفحة (لو كان في إعادة رندر كاملة كانت الحالة ممكن تضطرب)
    expect(firstChoice).toBeChecked();
    expect(screen.getByText(/سؤال رقم 1/)).toBeInTheDocument();
    expect(screen.getByText(/سؤال رقم 2/)).toBeInTheDocument();
    expect(screen.getByText(/سؤال رقم 3/)).toBeInTheDocument();
  }, 10000);

  it("لما الوقت يخلص، بيسلّم الامتحان تلقائيًا ويوجّه لصفحة النتيجة", async () => {
    const { submitExamAttempt, startExamAttempt } = await import("../../lib/api/exams");
    vi.mocked(startExamAttempt).mockResolvedValue(buildAttempt(1));
    vi.mocked(submitExamAttempt).mockResolvedValue({ totalScore: 0, maxPossibleScore: 15, fullyGraded: false });

    render(
      <MemoryRouter initialEntries={["/exams/9/take"]}>
        <Routes>
          <Route path="/exams/:examId/take" element={<ExamTakingPage />} />
        </Routes>
      </MemoryRouter>
    );
    await screen.findByText(/سؤال رقم 1/);

    await waitFor(() => expect(submitExamAttempt).toHaveBeenCalledWith(1, expect.any(Array)), {
      timeout: 3000,
    });
    await waitFor(() =>
      expect(mockNavigate).toHaveBeenCalledWith("/dashboard/attempts/1/result", { replace: true })
    );
  }, 10000);
});
