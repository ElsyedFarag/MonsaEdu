import { ChevronLeft, ChevronRight } from "lucide-react";
import { useCallback, useEffect, useRef, useState } from "react";
import { fetchActiveAds, type ActiveAd } from "../lib/api/lookups";
import { useLanguage } from "../lib/i18n/useLanguage";

const AUTOPLAY_MS = 5500;

export function AdsBanner() {
  const [ads, setAds] = useState<ActiveAd[]>([]);
  const [index, setIndex] = useState(0);
  const [isPaused, setIsPaused] = useState(false);
  const { language } = useLanguage();
  const isRtl = language === "ar";

  // بنستخدمهم عشان نميّز سحب المستخدم بإصبعه/الماوس عن أي حركة تانية، ومنسمحش لأوتوبلاي يشتغل
  // أثناء السحب نفسه
  const dragStartX = useRef<number | null>(null);
  const dragDeltaX = useRef(0);
  const trackRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    fetchActiveAds()
      .then(setAds)
      .catch(() => setAds([]));
  }, []);

  // لو عدد الإعلانات اتغيّر (مثلًا استجابة اتأخرت) والمؤشر بقى خارج النطاق، نرجعه لأول عنصر
  useEffect(() => {
    if (index >= ads.length) setIndex(0);
  }, [ads.length, index]);

  const goTo = useCallback(
    (next: number) => {
      if (ads.length === 0) return;
      setIndex(((next % ads.length) + ads.length) % ads.length);
    },
    [ads.length]
  );

  const goNext = useCallback(() => goTo(index + 1), [goTo, index]);
  const goPrev = useCallback(() => goTo(index - 1), [goTo, index]);

  // تشغيل تلقائي كل 5.5 ثانية - بيوقف لو المستخدم مادّي الماوس على السلايدر أو بيسحب بإصبعه،
  // وبيوقف خالص لو إعلان واحد بس (مفيش داعي)
  useEffect(() => {
    if (ads.length <= 1 || isPaused) return;
    const timer = window.setInterval(() => {
      setIndex((prev) => (prev + 1) % ads.length);
    }, AUTOPLAY_MS);
    return () => window.clearInterval(timer);
  }, [ads.length, isPaused]);

  if (ads.length === 0) return null;

  function handlePointerDown(e: React.PointerEvent) {
    dragStartX.current = e.clientX;
    dragDeltaX.current = 0;
    setIsPaused(true);
    trackRef.current?.setPointerCapture(e.pointerId);
  }

  function handlePointerMove(e: React.PointerEvent) {
    if (dragStartX.current === null) return;
    dragDeltaX.current = e.clientX - dragStartX.current;
  }

  function handlePointerUp(e: React.PointerEvent) {
    if (dragStartX.current === null) return;
    const delta = dragDeltaX.current;
    const threshold = 50;
    // في RTL الاتجاه البصري معكوس: سحب لليمين (delta موجب) معناه "اللي بعده" مش "اللي قبله"
    if (Math.abs(delta) > threshold) {
      const draggedForward = isRtl ? delta > 0 : delta < 0;
      if (draggedForward) goNext();
      else goPrev();
    }
    dragStartX.current = null;
    dragDeltaX.current = 0;
    trackRef.current?.releasePointerCapture(e.pointerId);
    setIsPaused(false);
  }

  return (
    <section className="mx-auto max-w-6xl px-6 pt-8" dir={isRtl ? "rtl" : "ltr"}>
      <div
        className="group relative overflow-hidden rounded-3xl bg-ink/5 shadow-lg shadow-ink/10 ring-1 ring-ink/10"
        onMouseEnter={() => setIsPaused(true)}
        onMouseLeave={() => setIsPaused(false)}
      >
        <div
          ref={trackRef}
          className="flex touch-pan-y transition-transform duration-500 ease-out"
          style={{ transform: `translateX(${isRtl ? index * 100 : -index * 100}%)` }}
          onPointerDown={handlePointerDown}
          onPointerMove={handlePointerMove}
          onPointerUp={handlePointerUp}
          onPointerCancel={handlePointerUp}
        >
          {ads.map((ad, adIndex) => {
            const content = (
              <div className="relative h-48 w-full shrink-0 select-none sm:h-64 md:h-80">
                {ad.imageUrl ? (
                  <>
                    <img
                      src={ad.imageUrl}
                      alt={ad.title}
                      draggable={false}
                      className="h-full w-full object-cover"
                    />
                    <div className="absolute inset-x-0 bottom-0 bg-gradient-to-t from-ink/85 via-ink/25 to-transparent px-6 pb-5 pt-14 sm:px-8">
                      <p className="font-display text-lg font-bold text-white sm:text-2xl">{ad.title}</p>
                    </div>
                  </>
                ) : (
                  <div className="flex h-full items-center justify-center bg-ink/5 px-6 text-center font-display text-xl font-bold text-ink">
                    {ad.title}
                  </div>
                )}
              </div>
            );

            return (
              <div key={ad.id} className="w-full shrink-0 basis-full">
                {ad.linkUrl ? (
                  <a href={ad.linkUrl} target="_blank" rel="noopener noreferrer" tabIndex={index === adIndex ? 0 : -1}>
                    {content}
                  </a>
                ) : (
                  content
                )}
              </div>
            );
          })}
        </div>

        {ads.length > 1 && (
          <>
            <button
              type="button"
              onClick={goPrev}
              aria-label={isRtl ? "الإعلان السابق" : "Previous ad"}
              className="absolute inset-y-0 start-0 flex w-12 items-center justify-center bg-gradient-to-r from-ink/25 to-transparent text-white opacity-0 transition-opacity duration-200 hover:from-ink/40 focus-visible:opacity-100 group-hover:opacity-100 rtl:bg-gradient-to-l sm:w-16"
            >
              <ChevronLeft className="h-7 w-7 rtl:hidden" />
              <ChevronRight className="hidden h-7 w-7 rtl:block" />
            </button>
            <button
              type="button"
              onClick={goNext}
              aria-label={isRtl ? "الإعلان التالي" : "Next ad"}
              className="absolute inset-y-0 end-0 flex w-12 items-center justify-center bg-gradient-to-l from-ink/25 to-transparent text-white opacity-0 transition-opacity duration-200 hover:from-ink/40 focus-visible:opacity-100 group-hover:opacity-100 rtl:bg-gradient-to-r sm:w-16"
            >
              <ChevronRight className="h-7 w-7 rtl:hidden" />
              <ChevronLeft className="hidden h-7 w-7 rtl:block" />
            </button>

            <div className="pointer-events-none absolute inset-x-0 bottom-3 flex items-center justify-center gap-2">
              {ads.map((ad, i) => (
                <button
                  key={ad.id}
                  type="button"
                  onClick={() => goTo(i)}
                  aria-label={`${isRtl ? "الانتقال للإعلان" : "Go to ad"} ${i + 1}`}
                  className={`pointer-events-auto h-1.5 rounded-full transition-all duration-300 ${
                    i === index ? "w-6 bg-marker" : "w-1.5 bg-white/60 hover:bg-white/90"
                  }`}
                />
              ))}
            </div>
          </>
        )}
      </div>
    </section>
  );
}
