import { type FormEvent, useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Trash2 } from "lucide-react";
import { deleteMyReview, fetchCourseReviews, fetchMyReview, submitReview } from "../lib/api/reviews";
import { getApiErrorMessage } from "../lib/api/client";
import { useAuth } from "../lib/auth/useAuth";
import type { CourseReviews } from "../types/review";
import { Card } from "./ui/Card";
import { Button } from "./ui/Button";
import { Textarea } from "./ui/Textarea";
import { StarRating } from "./ui/StarRating";
import { Spinner } from "./ui/Spinner";

export function ReviewsSection({ courseId }: { courseId: number }) {
  const { t, i18n } = useTranslation();
  const { isAuthenticated, user } = useAuth();
  const isStudent = user?.roles.includes("Student") ?? false;

  const timeLabel = (iso: string) =>
    new Date(iso).toLocaleDateString(i18n.language === "ar" ? "ar-EG" : "en-US", {
      year: "numeric",
      month: "long",
      day: "numeric",
    });

  const [reviews, setReviews] = useState<CourseReviews | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  const [myRating, setMyRating] = useState(0);
  const [myComment, setMyComment] = useState("");
  const [hasExistingReview, setHasExistingReview] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [isDeleting, setIsDeleting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState(false);

  useEffect(() => {
    fetchCourseReviews(courseId)
      .then(setReviews)
      .finally(() => setIsLoading(false));
  }, [courseId]);

  useEffect(() => {
    if (!isStudent) return;
    fetchMyReview(courseId).then((mine) => {
      if (mine) {
        setMyRating(mine.rating);
        setMyComment(mine.comment ?? "");
        setHasExistingReview(true);
      }
    });
  }, [courseId, isStudent]);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (myRating === 0) {
      setError(t("reviews.chooseRatingFirst"));
      return;
    }
    setError(null);
    setSuccess(false);
    setIsSaving(true);
    try {
      await submitReview(courseId, myRating, myComment.trim() || null);
      setHasExistingReview(true);
      setSuccess(true);
      const updated = await fetchCourseReviews(courseId);
      setReviews(updated);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSaving(false);
    }
  };

  const handleDelete = async () => {
    if (!window.confirm(t("reviews.confirmDelete"))) return;
    setError(null);
    setIsDeleting(true);
    try {
      await deleteMyReview(courseId);
      setMyRating(0);
      setMyComment("");
      setHasExistingReview(false);
      setSuccess(false);
      const updated = await fetchCourseReviews(courseId);
      setReviews(updated);
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsDeleting(false);
    }
  };

  return (
    <section className="mt-10">
      <div className="flex items-center gap-3">
        <h2 className="font-display text-xl font-bold text-ink">{t("reviews.studentOpinions")}</h2>
        {reviews && reviews.totalCount > 0 && (
          <span className="flex items-center gap-2 text-sm text-slate">
            <StarRating value={Math.round(reviews.averageRating)} size={16} />
            {reviews.averageRating} ({t("courseDetails.ratingsCount", { count: reviews.totalCount })})
          </span>
        )}
      </div>

      {isStudent && (
        <Card className="mt-4 p-5">
          <p className="mb-2 text-sm font-bold text-ink">{t("reviews.rateThisCourse")}</p>
          <form onSubmit={handleSubmit} className="space-y-3">
            <StarRating value={myRating} onChange={setMyRating} size={24} />
            <Textarea
              value={myComment}
              onChange={(e) => setMyComment(e.target.value)}
              placeholder={t("reviews.commentPlaceholder")}
              rows={3}
            />
            {error && <p className="text-sm text-clay">{error}</p>}
            {success && <p className="text-sm text-pine">{t("reviews.saved")}</p>}
            <div className="flex items-center gap-2">
              <Button type="submit" size="sm" isLoading={isSaving}>
                {t("reviews.save")}
              </Button>
              {hasExistingReview && (
                <Button type="button" size="sm" variant="ghost" isLoading={isDeleting} onClick={handleDelete}>
                  <Trash2 className="h-4 w-4" />
                  {t("reviews.delete")}
                </Button>
              )}
            </div>
          </form>
        </Card>
      )}

      {!isAuthenticated && <p className="mt-3 text-sm text-slate">{t("reviews.loginToRate")}</p>}

      <div className="mt-5 space-y-3">
        {isLoading ? (
          <div className="flex justify-center py-6">
            <Spinner />
          </div>
        ) : !reviews || reviews.items.length === 0 ? (
          <p className="text-slate">{t("reviews.none")}</p>
        ) : (
          reviews.items.map((r) => (
            <Card key={r.id} className="p-4">
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-2">
                  <span className="flex h-9 w-9 items-center justify-center rounded-full bg-marker/20 font-display font-bold text-ink">
                    {r.studentName.charAt(0)}
                  </span>
                  <div>
                    <p className="font-bold text-ink">{r.studentName}</p>
                    <p className="text-xs text-slate">{timeLabel(r.createdAt)}</p>
                  </div>
                </div>
                <StarRating value={r.rating} size={16} />
              </div>
              {r.comment && <p className="mt-3 leading-relaxed text-ink/80">{r.comment}</p>}
            </Card>
          ))
        )}
      </div>
    </section>
  );
}
