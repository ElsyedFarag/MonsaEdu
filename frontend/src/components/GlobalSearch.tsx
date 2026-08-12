import { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { Search, Star, User } from "lucide-react";
import { fetchGlobalSearch } from "../lib/api/search";
import type { GlobalSearchResult } from "../types/search";
import { Spinner } from "./ui/Spinner";

// بحث موحّد ظاهر في شريط التنقل بأي صفحة - Dropdown خفيف بيدور في المواد والمدرّسين
// مع بعض، بعد Debounce بسيط عشان منضربش الـ API مع كل حرف. لو الطالب مسجّلش دخول
// برضه يقدر يستخدمه عادي لأن الإندبوينت عام (AllowAnonymous)
export function GlobalSearch() {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const [term, setTerm] = useState("");
  const [open, setOpen] = useState(false);
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState<GlobalSearchResult | null>(null);
  const containerRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const trimmed = term.trim();
    if (trimmed.length < 2) {
      setResult(null);
      setLoading(false);
      return;
    }

    const controller = new AbortController();
    setLoading(true);
    const timeout = setTimeout(() => {
      fetchGlobalSearch(trimmed, controller.signal)
        .then(setResult)
        .catch(() => {
          // طلب اتلغى بسبب كتابة حرف جديد - مش خطأ فعلي، تجاهله
        })
        .finally(() => setLoading(false));
    }, 350);

    return () => {
      clearTimeout(timeout);
      controller.abort();
    };
  }, [term]);

  useEffect(() => {
    const onClickOutside = (e: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(e.target as Node)) setOpen(false);
    };
    document.addEventListener("mousedown", onClickOutside);
    return () => document.removeEventListener("mousedown", onClickOutside);
  }, []);

  const goToResults = () => {
    const trimmed = term.trim();
    if (!trimmed) return;
    setOpen(false);
    navigate(`/?search=${encodeURIComponent(trimmed)}`);
  };

  const hasResults = !!result && (result.courses.length > 0 || result.teachers.length > 0);
  const showDropdown = open && term.trim().length > 0;

  return (
    <div ref={containerRef} className="relative w-full max-w-xs">
      <div className="relative">
        <Search className="pointer-events-none absolute inset-y-0 start-3 my-auto h-4 w-4 text-slate/60" />
        <input
          value={term}
          onChange={(e) => setTerm(e.target.value)}
          onFocus={() => setOpen(true)}
          onKeyDown={(e) => e.key === "Enter" && goToResults()}
          placeholder={t("nav.searchPlaceholder")}
          className="w-full rounded-lg border border-ink/10 bg-surface py-2 ps-9 pe-3 text-sm text-ink placeholder:text-slate/60 focus:border-marker focus:outline-none"
        />
      </div>

      {showDropdown && (
        <div className="absolute start-0 top-full z-40 mt-2 w-80 max-w-[90vw] rounded-xl border border-ink/10 bg-surface p-2 shadow-lg">
          {loading ? (
            <div className="flex items-center justify-center py-6">
              <Spinner className="h-5 w-5" />
            </div>
          ) : term.trim().length < 2 ? (
            <p className="px-3 py-4 text-center text-sm text-slate">{t("nav.searchMinChars")}</p>
          ) : !hasResults ? (
            <p className="px-3 py-4 text-center text-sm text-slate">{t("nav.searchNoResults")}</p>
          ) : (
            <>
              {result!.courses.length > 0 && (
                <div className="mb-1">
                  <p className="px-3 py-1 text-xs font-bold text-slate/70">{t("nav.searchCoursesGroup")}</p>
                  {result!.courses.map((c) => (
                    <button
                      key={c.id}
                      onClick={() => {
                        setOpen(false);
                        navigate(`/courses/${c.id}`);
                      }}
                      className="flex w-full items-center gap-2.5 rounded-lg px-3 py-2 text-start hover:bg-ink/5"
                    >
                      {c.coverImageUrl ? (
                        <img src={c.coverImageUrl} alt="" className="h-9 w-9 rounded-md object-cover" />
                      ) : (
                        <div className="flex h-9 w-9 items-center justify-center rounded-md bg-marker/15 text-xs font-bold text-marker-dark">
                          {c.title.charAt(0)}
                        </div>
                      )}
                      <span className="min-w-0">
                        <span className="block truncate text-sm font-bold text-ink">{c.title}</span>
                        <span className="block truncate text-xs text-slate">{c.teacherName} · {c.subjectName}</span>
                      </span>
                    </button>
                  ))}
                </div>
              )}

              {result!.teachers.length > 0 && (
                <div>
                  <p className="px-3 py-1 text-xs font-bold text-slate/70">{t("nav.searchTeachersGroup")}</p>
                  {result!.teachers.map((tch) => (
                    <button
                      key={tch.id}
                      onClick={() => {
                        setOpen(false);
                        navigate(`/teachers/${tch.id}`);
                      }}
                      className="flex w-full items-center gap-2.5 rounded-lg px-3 py-2 text-start hover:bg-ink/5"
                    >
                      {tch.profileImageUrl ? (
                        <img src={tch.profileImageUrl} alt="" className="h-9 w-9 rounded-full object-cover" />
                      ) : (
                        <div className="flex h-9 w-9 items-center justify-center rounded-full bg-pine-light text-pine">
                          <User className="h-4 w-4" />
                        </div>
                      )}
                      <span className="min-w-0 flex-1">
                        <span className="block truncate text-sm font-bold text-ink">{tch.fullName}</span>
                      </span>
                      {tch.averageRating > 0 && (
                        <span className="flex shrink-0 items-center gap-0.5 text-xs font-bold text-marker-dark">
                          <Star className="h-3.5 w-3.5 fill-marker text-marker" />
                          {tch.averageRating}
                        </span>
                      )}
                    </button>
                  ))}
                </div>
              )}

              <button
                onClick={goToResults}
                className="mt-1 w-full rounded-lg px-3 py-2 text-start text-sm font-bold text-marker-dark hover:bg-ink/5"
              >
                {t("nav.searchViewAll", { term: term.trim() })}
              </button>
            </>
          )}
        </div>
      )}
    </div>
  );
}
