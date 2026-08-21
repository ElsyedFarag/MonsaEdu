// روابط زي يوتيوب/فيميو (اللي المدرس بيقدر يلصقها في "رابط فيديو خارجي" - راجع
// CourseManagePage.tsx) هي روابط صفحة ويب، مش ملف فيديو مباشر، فعنصر <video> العادي
// مبيقدرش يشغّلها (بيحتاج src يشاور على ملف/Stream مباشر). لازم تتحوّل لرابط "embed" وتتحط
// جوه <iframe> بدل كده. الفيديوهات المرفوعة (mp4..) أو روابط HLS (.m3u8) بتفضل شغالة عادي
// بعنصر <video> زي ما هي، مبتدخلش هنا خالص.
export interface EmbeddableVideo {
  provider: "youtube" | "vimeo";
  embedUrl: string;
}

export function getEmbeddableVideo(url: string): EmbeddableVideo | null {
  let parsed: URL;
  try {
    parsed = new URL(url);
  } catch {
    return null;
  }

  const host = parsed.hostname.replace(/^www\.|^m\./, "").toLowerCase();

  if (host === "youtube.com") {
    if (parsed.pathname.startsWith("/embed/")) return { provider: "youtube", embedUrl: url };

    const videoId = parsed.searchParams.get("v");
    if (videoId) return { provider: "youtube", embedUrl: `https://www.youtube.com/embed/${videoId}` };

    const shortsMatch = parsed.pathname.match(/^\/shorts\/([^/]+)/);
    if (shortsMatch) return { provider: "youtube", embedUrl: `https://www.youtube.com/embed/${shortsMatch[1]}` };

    return null;
  }

  if (host === "youtu.be") {
    const videoId = parsed.pathname.slice(1).split("/")[0];
    return videoId ? { provider: "youtube", embedUrl: `https://www.youtube.com/embed/${videoId}` } : null;
  }

  if (host === "vimeo.com") {
    const idMatch = parsed.pathname.match(/^\/(\d+)/);
    return idMatch ? { provider: "vimeo", embedUrl: `https://player.vimeo.com/video/${idMatch[1]}` } : null;
  }

  if (host === "player.vimeo.com") {
    return { provider: "vimeo", embedUrl: url };
  }

  return null;
}
