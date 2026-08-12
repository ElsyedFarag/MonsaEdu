import { useEffect } from "react";

// بيوصّل فيديو HLS (رابط .m3u8 - راجع FfmpegVideoTranscodingService في الباك إند) بعنصر
// <video> عادي، بدعم البث التكيفي (Adaptive Bitrate - بند 4 في وثيقة المتطلبات). ثلاث حالات:
// 1) الرابط مش HLS (mp4 عادي مثلًا، أو الفيديو لسه بيتحوّل في الخلفية) → src مباشر عادي، عمل المتصفح الطبيعي
// 2) الرابط HLS ومتصفح فيه دعم أصلي (Safari/iOS) → src مباشر برضه، المتصفح بيتعامل معاه لوحده
// 3) الرابط HLS ومفيش دعم أصلي (Chrome/Firefox/Edge) → بنحمّل مكتبة hls.js ديناميكيًا (Code
//    Splitting - مش كل الطلاب هيحتاجوها لو الفيديو لسه بيتحوّل أو مش HLS) ونوصّلها بالعنصر
export function useHlsVideoSource(videoRef: React.RefObject<HTMLVideoElement | null>, src: string | null | undefined) {
  useEffect(() => {
    const video = videoRef.current;
    if (!video || !src) return;

    const isHls = src.includes(".m3u8");
    const hasNativeHlsSupport = video.canPlayType("application/vnd.apple.mpegurl") !== "";

    if (!isHls || hasNativeHlsSupport) {
      video.src = src;
      return;
    }

    let hlsInstance: import("hls.js").default | null = null;
    let cancelled = false;

    import("hls.js").then(({ default: Hls }) => {
      if (cancelled) return;
      if (!Hls.isSupported()) {
        // آخر حل: نجرب src مباشر - غالبًا مش هيشتغل، بس أفضل من مفيش فيديو خالص
        video.src = src;
        return;
      }
      hlsInstance = new Hls();
      hlsInstance.loadSource(src);
      hlsInstance.attachMedia(video);
    });

    return () => {
      cancelled = true;
      hlsInstance?.destroy();
    };
  }, [videoRef, src]);
}
