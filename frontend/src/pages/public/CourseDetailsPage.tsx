import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Lock, PlayCircle } from "lucide-react";
import { fetchCourseById } from "../../lib/api/courses";
import { useAuth } from "../../lib/auth/useAuth";
import type { CourseDetails } from "../../types/course";
import { Card } from "../../components/ui/Card";
import { Button } from "../../components/ui/Button";
import { Spinner } from "../../components/ui/Spinner";
import { StarRating } from "../../components/ui/StarRating";
import { ReviewsSection } from "../../components/ReviewsSection";
import { Seo } from "../../components/Seo";

export function CourseDetailsPage() {
  const { t } = useTranslation();
  const { id } = useParams<{ id: string }>();
  const { isAuthenticated, user } = useAuth();
  const [course, setCourse] = useState<CourseDetails | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  function formatDuration(seconds: number | null) {
    if (!seconds) return null;
    const minutes = Math.round(seconds / 60);
    return t("courseDetails.minutes", { count: minutes });
  }

  useEffect(() => {
    if (!id) return;
    setIsLoading(true);
    fetchCourseById(Number(id))
      .then(setCourse)
      .finally(() => setIsLoading(false));
  }, [id]);

  if (isLoading) {
    return (
      <div className="flex min-h-[60vh] items-center justify-center">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  if (!course) {
    return <p className="py-20 text-center text-slate">{t("courseDetails.notFound")}</p>;
  }

  return (
    <div className="mx-auto max-w-4xl px-6 py-10">
      <Seo
        title={course.title}
        description={
          course.description
            ? course.description.slice(0, 160)
            : `${course.title} - ${course.subjectName} ${course.gradeName} مع ${course.teacherName}`
        }
        image={course.coverImageUrl ?? undefined}
      />
      {course.coverImageUrl && (
        <img
          src={course.coverImageUrl}
          alt={course.title}
          className="mb-6 h-56 w-full rounded-2xl object-cover sm:h-72"
        />
      )}
      <p className="text-sm font-bold text-marker-dark">
        {course.subjectName} · {course.gradeName}
      </p>
      <h1 className="mt-2 font-display text-3xl font-black text-ink">{course.title}</h1>
      <p className="mt-2 text-slate">
        {t("courseDetails.withTeacherPrefix")}{" "}
        <Link to={`/teachers/${course.teacherId}`} className="font-bold text-ink underline decoration-marker decoration-2">
          {course.teacherName}
        </Link>
      </p>
      {course.reviewsCount > 0 && (
        <div className="mt-2 flex items-center gap-2">
          <StarRating value={Math.round(course.averageRating)} size={16} />
          <span className="text-sm text-slate">
            {course.averageRating} ({t("courseDetails.ratingsCount", { count: course.reviewsCount })})
          </span>
        </div>
      )}

      {course.description && <p className="mt-6 leading-relaxed text-ink/80">{course.description}</p>}

      <Card className="mt-8 flex flex-wrap items-center justify-between gap-4 p-6">
        <div>
          <p className="text-sm text-slate">{t("courseDetails.subscriptionPrice")}</p>
          <p className="font-display text-2xl font-extrabold text-ink">
            {course.price === 0 ? t("courseDetails.free") : t("courseCard.egp", { price: course.price })}
          </p>
        </div>
        {!isAuthenticated ? (
          <Link to="/login">
            <Button size="lg">{t("courseDetails.loginToSubscribe")}</Button>
          </Link>
        ) : user?.roles.includes("Student") ? (
          <Link to={`/dashboard/checkout/${course.id}`}>
            <Button size="lg">{t("courseDetails.subscribeNow")}</Button>
          </Link>
        ) : null}
      </Card>

      <section className="mt-10">
        <h2 className="font-display text-xl font-bold text-ink">{t("courseDetails.content")}</h2>
        <div className="mt-4 space-y-2">
          {course.lessons.map((lesson) => {
            const content = (
              <Card
                className={`flex flex-wrap items-center justify-between gap-3 p-4 ${
                  lesson.isFreePreview ? "transition-colors hover:bg-ink/5" : "opacity-70"
                }`}
              >
                <div className="flex items-center gap-3">
                  {lesson.isFreePreview ? (
                    <PlayCircle className="h-5 w-5 text-pine" />
                  ) : (
                    <Lock className="h-5 w-5 text-slate" />
                  )}
                  <span className="font-bold text-ink">{lesson.title}</span>
                  {lesson.isFreePreview && (
                    <span className="rounded-full bg-marker/60 px-2 py-0.5 text-xs font-bold text-ink">
                      {t("courseDetails.freePreview")}
                    </span>
                  )}
                </div>
                {formatDuration(lesson.durationSeconds) && (
                  <span className="text-sm text-slate">{formatDuration(lesson.durationSeconds)}</span>
                )}
              </Card>
            );

            if (!lesson.isFreePreview) return <div key={lesson.id}>{content}</div>;

            return (
              <Link key={lesson.id} to={isAuthenticated ? `/dashboard/lessons/${lesson.id}/watch` : "/login"}>
                {content}
              </Link>
            );
          })}
          {course.lessons.length === 0 && <p className="text-slate">{t("courseDetails.noLessons")}</p>}
        </div>
      </section>

      <ReviewsSection courseId={course.id} />
    </div>
  );
}
