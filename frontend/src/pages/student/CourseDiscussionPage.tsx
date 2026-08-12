import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { DiscussionSection } from "../../components/DiscussionSection";

export function CourseDiscussionPage() {
  const { t } = useTranslation();
  const { courseId } = useParams<{ courseId: string }>();

  if (!courseId) return null;

  return (
    <div className="mx-auto max-w-2xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("lessonQuestions.courseTitle")}</h1>
      <p className="mt-1 text-slate">{t("lessonQuestions.courseSubtitle")}</p>
      <DiscussionSection scope={{ type: "course", courseId: Number(courseId) }} />
    </div>
  );
}
