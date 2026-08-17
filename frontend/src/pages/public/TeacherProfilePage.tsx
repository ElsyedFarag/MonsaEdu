import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { GraduationCap } from "lucide-react";
import { fetchTeacherProfile, type TeacherProfile } from "../../lib/api/home";
import { fetchTeacherReviews } from "../../lib/api/reviews";
import { fetchCourses } from "../../lib/api/courses";
import { getApiErrorMessage } from "../../lib/api/client";
import type { TeacherReviews } from "../../types/review";
import type { CourseListItem } from "../../types/course";
import { CourseCard } from "../../components/CourseCard";
import { Card } from "../../components/ui/Card";
import { StarRating } from "../../components/ui/StarRating";
import { Spinner } from "../../components/ui/Spinner";
import { Seo } from "../../components/Seo";

export function TeacherProfilePage() {
  const { t, i18n } = useTranslation();
  const { teacherId } = useParams<{ teacherId: string }>();
  const id = Number(teacherId);

  const [profile, setProfile] = useState<TeacherProfile | null>(null);
  const [courses, setCourses] = useState<CourseListItem[]>([]);
  const [reviews, setReviews] = useState<TeacherReviews | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    setIsLoading(true);
    setError(null);
    Promise.all([fetchTeacherProfile(id), fetchCourses({ teacherId: id, pageSize: 50 }), fetchTeacherReviews(id)])
      .then(([profileData, coursesData, reviewsData]) => {
        setProfile(profileData);
        setCourses(coursesData);
        setReviews(reviewsData);
      })
      .catch((err) => setError(getApiErrorMessage(err)))
      .finally(() => setIsLoading(false));
  }, [id]);

  if (isLoading) {
    return (
      <div className="flex justify-center py-24">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  if (error || !profile) {
    return (
      <div className="mx-auto max-w-lg py-24 text-center">
        <p className="font-bold text-ink">{error ?? t("teacherProfile.notFound")}</p>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-5xl px-6 py-10">
      <Seo
        title={profile.fullName}
        description={profile.bio ? profile.bio.slice(0, 160) : t("teacherProfile.coursesCount", { count: profile.coursesCount })}
        image={profile.profileImageUrl ?? undefined}
        type="profile"
      />
      <div className="flex flex-col items-center gap-4 text-center sm:flex-row sm:items-start sm:text-start">
        <div className="flex h-24 w-24 shrink-0 items-center justify-center overflow-hidden rounded-full bg-marker/20 text-3xl font-extrabold text-marker-dark">
          {profile.profileImageUrl ? (
            <img src={profile.profileImageUrl} alt={profile.fullName} className="h-full w-full object-cover" />
          ) : (
            <GraduationCap className="h-10 w-10" />
          )}
        </div>
        <div>
          <h1 className="font-display text-2xl font-extrabold text-ink">{profile.fullName}</h1>
          <div className="mt-2 flex flex-wrap items-center justify-center gap-3 sm:justify-start">
            {profile.reviewsCount > 0 && (
              <span className="flex items-center gap-1.5 text-sm text-slate">
                <StarRating value={Math.round(profile.averageRating)} size={16} />
                {profile.averageRating} ({t("courseDetails.ratingsCount", { count: profile.reviewsCount })})
              </span>
            )}
            <span className="text-sm text-slate">{t("teacherProfile.coursesCount", { count: profile.coursesCount })}</span>
          </div>
          {profile.bio && <p className="mt-3 max-w-xl leading-relaxed text-ink/80">{profile.bio}</p>}
        </div>
      </div>

      <section className="mt-10">
        <h2 className="mb-4 font-display text-xl font-bold text-ink">{t("teacherProfile.coursesTitle")}</h2>
        {courses.length === 0 ? (
          <p className="text-slate">{t("teacherProfile.noCourses")}</p>
        ) : (
          <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {courses.map((course) => (
              <CourseCard key={course.id} course={course} />
            ))}
          </div>
        )}
      </section>

      <section className="mt-10">
        <h2 className="mb-4 font-display text-xl font-bold text-ink">{t("reviews.studentOpinions")}</h2>
        {!reviews || reviews.items.length === 0 ? (
          <p className="text-slate">{t("teacherProfile.noReviews")}</p>
        ) : (
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            {reviews.items.map((r) => (
              <Card key={r.id} className="p-5">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <p className="font-bold text-ink">{r.studentName}</p>
                  <StarRating value={r.rating} size={14} />
                </div>
                <p className="mt-1 text-xs text-slate">{r.courseTitle}</p>
                {r.comment && <p className="mt-3 text-sm leading-relaxed text-ink/80">{r.comment}</p>}
                <p className="mt-2 text-xs text-slate">
                  {new Date(r.createdAt).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US")}
                </p>
              </Card>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
