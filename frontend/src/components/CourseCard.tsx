import { memo, type MouseEvent } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { BookOpen, Heart, User2 } from "lucide-react";
import { Card } from "./ui/Card";
import { Badge } from "./ui/Badge";
import { StarRating } from "./ui/StarRating";
import { useAuth } from "../lib/auth/useAuth";
import { useWishlist } from "../lib/wishlist/useWishlist";

// Pick بدل استيراد CourseListItem كامل - عشان CourseCard يقدر يترندر أي شكل بيانات فيه نفس
// الحقول دي (زي FeaturedCourse بتاع قسم "الأكثر طلبًا")، من غير ما نحتاج نضيف حقول زيادة
// (isPublished مثلًا) مش مستخدمة أصلًا في الكارت نفسه
type CourseCardData = {
  id: number;
  title: string;
  price: number;
  coverImageUrl: string | null;
  teacherName: string;
  subjectName: string;
  gradeName: string;
  averageRating: number;
  reviewsCount: number;
};

// بنستخدم memo هنا عشان لما الصفحة الرئيسية تعيد الرندر (كل ما المستخدم يكتب في خانة البحث،
// أو تتغيّر حالة isLoading، إلخ) من غير ما بيانات الكورس (course prop) نفسها تتغيّر، React
// يتجاهل إعادة رندر كروت الشبكة كلها (ممكن تكون 20+ كارت) ويوفّر شغل غير ضروري - ده بيقلل
// الحمل على الـ Main Thread ويحسّن الإحساس بالسلاسة في صفحة فيها شبكة كورسات كبيرة
export const CourseCard = memo(function CourseCard({ course }: { course: CourseCardData }) {
  const { t } = useTranslation();
  const { user } = useAuth();
  const { isWishlisted, toggle } = useWishlist(course.id);
  const isStudent = !!user?.roles.includes("Student");

  function handleWishlistClick(e: MouseEvent) {
    e.preventDefault();
    e.stopPropagation();
    toggle();
  }

  return (
    <Link to={`/courses/${course.id}`} className="block h-full">
      <Card className="group h-full overflow-hidden transition-shadow hover:shadow-md">
        <div className="relative h-36 w-full overflow-hidden bg-ink">
          {course.coverImageUrl ? (
            <img
              src={course.coverImageUrl}
              alt={course.title}
              loading="lazy"
              decoding="async"
              className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
            />
          ) : (
            <div className="flex h-full items-center justify-center">
              <BookOpen className="h-10 w-10 text-paper/40" />
            </div>
          )}
          <div className="absolute top-3 end-3">
            <Badge tone="neutral">{course.gradeName}</Badge>
          </div>
          {isStudent && (
            <button
              type="button"
              onClick={handleWishlistClick}
              aria-label={t(isWishlisted ? "common.removeFromWishlist" : "common.addToWishlist")}
              className="absolute start-3 top-3 flex h-8 w-8 items-center justify-center rounded-full bg-paper/90 shadow-sm transition-colors hover:bg-paper"
            >
              <Heart className={isWishlisted ? "h-4 w-4 fill-marker-dark text-marker-dark" : "h-4 w-4 text-ink/60"} />
            </button>
          )}
        </div>

        <div className="p-4">
          <p className="text-xs font-bold text-marker-dark">{course.subjectName}</p>
          <h3 className="mt-1 font-display text-lg font-bold text-ink line-clamp-2">{course.title}</h3>

          {course.reviewsCount > 0 && (
            <div className="mt-1 flex items-center gap-1.5">
              <StarRating value={Math.round(course.averageRating)} size={13} />
              <span className="text-xs text-slate">({course.reviewsCount})</span>
            </div>
          )}

          <div className="mt-3 flex items-center justify-between gap-2 border-t border-ink/10 pt-3">
            <span className="flex min-w-0 items-center gap-1.5 text-sm text-slate">
              <User2 className="h-4 w-4 shrink-0" />
              <span className="truncate">{course.teacherName}</span>
            </span>
            <span className="shrink-0 font-display font-extrabold text-ink">
              {course.price === 0 ? t("courseCard.free") : t("courseCard.egp", { price: course.price })}
            </span>
          </div>
        </div>
      </Card>
    </Link>
  );
});
