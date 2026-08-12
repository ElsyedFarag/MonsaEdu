import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Heart } from "lucide-react";
import { fetchMyWishlist } from "../../lib/api/wishlist";
import type { CourseListItem } from "../../types/course";
import { CourseCard } from "../../components/CourseCard";
import { Card } from "../../components/ui/Card";
import { Spinner } from "../../components/ui/Spinner";

export function MyWishlistPage() {
  const { t } = useTranslation();
  const [courses, setCourses] = useState<CourseListItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    fetchMyWishlist()
      .then(setCourses)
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
    <div className="mx-auto max-w-5xl">
      <h1 className="font-display text-2xl font-extrabold text-ink">{t("myWishlist.title")}</h1>

      {courses.length === 0 ? (
        <Card className="mt-6 p-10 text-center">
          <Heart className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("myWishlist.empty")}</p>
          <Link to="/" className="mt-2 inline-block text-sm font-bold text-ink underline decoration-marker decoration-2">
            {t("common.browseCourses")}
          </Link>
        </Card>
      ) : (
        <div className="mt-6 grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {courses.map((course) => (
            <CourseCard key={course.id} course={course} />
          ))}
        </div>
      )}
    </div>
  );
}
