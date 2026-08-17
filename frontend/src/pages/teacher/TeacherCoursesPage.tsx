import { type FormEvent, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { BookOpen, Plus } from "lucide-react";
import { createCourse, fetchTeacherCourses } from "../../lib/api/teacherCourses";
import { fetchGrades, fetchSubjects } from "../../lib/api/lookups";
import { getApiErrorMessage } from "../../lib/api/client";
import type { TeacherCourse } from "../../types/teacherCourse";
import type { Grade, Subject } from "../../types/course";
import { Card } from "../../components/ui/Card";
import { Badge } from "../../components/ui/Badge";
import { Button } from "../../components/ui/Button";
import { Input } from "../../components/ui/Input";
import { Select } from "../../components/ui/Select";
import { Textarea } from "../../components/ui/Textarea";
import { Modal } from "../../components/ui/Modal";
import { Spinner } from "../../components/ui/Spinner";

function CreateCourseModal({ onClose, onCreated }: { onClose: () => void; onCreated: () => void }) {
  const { t } = useTranslation();
  const [grades, setGrades] = useState<Grade[]>([]);
  const [subjects, setSubjects] = useState<Subject[]>([]);
  const [gradeId, setGradeId] = useState("");
  const [subjectId, setSubjectId] = useState("");
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [coverImageUrl, setCoverImageUrl] = useState("");
  const [price, setPrice] = useState("0");
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    fetchGrades().then(setGrades);
  }, []);

  useEffect(() => {
    if (gradeId) fetchSubjects(Number(gradeId)).then(setSubjects);
    setSubjectId("");
  }, [gradeId]);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsSubmitting(true);
    try {
      await createCourse({
        subjectId: Number(subjectId),
        gradeId: Number(gradeId),
        title,
        description: description || undefined,
        coverImageUrl: coverImageUrl || undefined,
        price: Number(price),
      });
      onCreated();
      onClose();
    } catch (err) {
      setError(getApiErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Modal title={t("teacherCourses.createTitle")} onClose={onClose}>
      <form onSubmit={handleSubmit} className="flex flex-col gap-4">
        <Input label={t("teacherCourses.courseTitle")} name="courseTitle" value={title} onChange={(e) => setTitle(e.target.value)} required />
        <Textarea label={t("teacherCourses.description")} name="description" value={description} onChange={(e) => setDescription(e.target.value)} />
        <Input
          label={t("teacherCourses.coverImageUrl")} name="coverImageUrl"
          value={coverImageUrl}
          onChange={(e) => setCoverImageUrl(e.target.value)}
          placeholder="https://..."
        />
        <div className="grid grid-cols-2 gap-3">
          <Select label={t("teacherCourses.grade")} name="grade" value={gradeId} onChange={(e) => setGradeId(e.target.value)} required>
            <option value="">{t("teacherCourses.chooseGrade")}</option>
            {grades.map((g) => (
              <option key={g.id} value={g.id}>
                {g.name}
              </option>
            ))}
          </Select>
          <Select label={t("teacherCourses.subject")} name="subject" value={subjectId} onChange={(e) => setSubjectId(e.target.value)} required disabled={!gradeId}>
            <option value="">{t("teacherCourses.chooseSubject")}</option>
            {subjects.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </Select>
        </div>
        <Input label={t("teacherCourses.price")} name="price" type="number" min={0} value={price} onChange={(e) => setPrice(e.target.value)} required />

        {error && <p className="text-sm text-clay">{error}</p>}

        <Button type="submit" isLoading={isSubmitting}>
          {t("teacherCourses.create")}
        </Button>
        <p className="text-center text-xs text-slate">{t("teacherCourses.pendingReviewNote")}</p>
      </form>
    </Modal>
  );
}

export function TeacherCoursesPage() {
  const { t } = useTranslation();
  const [courses, setCourses] = useState<TeacherCourse[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [showModal, setShowModal] = useState(false);

  const load = () => {
    setIsLoading(true);
    fetchTeacherCourses()
      .then(setCourses)
      .finally(() => setIsLoading(false));
  };

  useEffect(load, []);

  return (
    <div className="mx-auto max-w-4xl">
      <div className="mb-6 flex items-center justify-between">
        <h1 className="font-display text-2xl font-extrabold text-ink">{t("sidebar.teacherCourses")}</h1>
        <Button size="sm" onClick={() => setShowModal(true)}>
          <Plus className="h-4 w-4" />
          {t("teacherCourses.newCourse")}
        </Button>
      </div>

      {isLoading ? (
        <div className="flex justify-center py-20">
          <Spinner className="h-8 w-8" />
        </div>
      ) : courses.length === 0 ? (
        <Card className="p-10 text-center">
          <BookOpen className="mx-auto h-10 w-10 text-slate/50" />
          <p className="mt-4 font-bold text-ink">{t("teacherCourses.empty")}</p>
        </Card>
      ) : (
        <div className="space-y-3">
          {courses.map((course) => (
            <Link key={course.id} to={`/dashboard/courses/${course.id}/manage`}>
              <Card className="flex flex-wrap items-center justify-between gap-3 p-5 transition-shadow hover:shadow-md">
                <div>
                  <p className="text-xs font-bold text-marker-dark">
                    {course.subjectName} · {course.gradeName}
                  </p>
                  <h3 className="mt-1 font-display text-lg font-bold text-ink">{course.title}</h3>
                  <p className="mt-1 text-sm text-slate">{t("teacherCourses.lessonsCount", { count: course.lessonsCount })}</p>
                </div>
                <Badge tone={course.isPublished ? "success" : "warning"}>
                  {course.isPublished ? t("teacherCourses.published") : t("teacherCourses.underReview")}
                </Badge>
              </Card>
            </Link>
          ))}
        </div>
      )}

      {showModal && <CreateCourseModal onClose={() => setShowModal(false)} onCreated={load} />}
    </div>
  );
}
