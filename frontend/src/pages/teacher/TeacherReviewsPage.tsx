import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Star } from "lucide-react";
import { fetchMyTeacherReviews } from "../../lib/api/reviews";
import type { TeacherReviews } from "../../types/review";
import { Card } from "../../components/ui/Card";
import { StarRating } from "../../components/ui/StarRating";
import { Spinner } from "../../components/ui/Spinner";

export function TeacherReviewsPage() {
  const { t, i18n } = useTranslation();
  const [reviews, setReviews] = useState<TeacherReviews | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  const timeLabel = (iso: string) =>
    new Date(iso).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US", {
      year: "numeric",
      month: "long",
      day: "numeric",
    });

  useEffect(() => {
    fetchMyTeacherReviews()
      .then(setReviews)
      .finally(() => setIsLoading(false));
  }, []);

  if (isLoading) {
    return (
      <div className="flex justify-center py-20">
        <Spinner className="h-8 w-8" />
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-3xl">
      <div className="mb-6 flex items-center gap-3">
        <h1 className="font-display text-2xl font-extrabold text-ink">{t("sidebar.reviews")}</h1>
        {reviews && reviews.totalCount > 0 && (
          <span className="flex items-center gap-2 text-sm text-slate">
            <StarRating value={Math.round(reviews.averageRating)} size={16} />
            {reviews.averageRating} ({t("courseDetails.ratingsCount", { count: reviews.totalCount })})
          </span>
        )}
      </div>

      {!reviews || reviews.items.length === 0 ? (
        <Card className="p-10 text-center">
          <Star className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("teacherReviews.empty")}</p>
        </Card>
      ) : (
        <div className="space-y-3">
          {reviews.items.map((r) => (
            <Card key={r.id} className="p-4">
              <div className="flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-2">
                  <span className="flex h-9 w-9 items-center justify-center rounded-full bg-marker/20 font-display font-bold text-ink">
                    {r.studentName.charAt(0)}
                  </span>
                  <div>
                    <p className="font-bold text-ink">{r.studentName}</p>
                    <p className="text-xs text-slate">
                      {r.courseTitle} · {timeLabel(r.createdAt)}
                    </p>
                  </div>
                </div>
                <StarRating value={r.rating} size={16} />
              </div>
              {r.comment && <p className="mt-3 leading-relaxed text-ink/80">{r.comment}</p>}
            </Card>
          ))}
        </div>
      )}
    </div>
  );
}
