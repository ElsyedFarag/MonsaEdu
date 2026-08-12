import axios, { AxiosError, type InternalAxiosRequestConfig } from "axios";

// عنوان الـ API - في الإنتاج بيتحدد عن طريق متغير بيئة VITE_API_URL وقت البناء
const baseURL = import.meta.env.VITE_API_URL ?? "https://localhost:5001/api";

// withCredentials لازم تكون true عشان المتصفح يبعت (ويقبل) كوكي توكن التحديث httpOnly
// (monsaedu_rt) اللي بيحطها الباك اند - من غيرها الكوكي مش هتتبعت خالص مع نداءات الـ API
export const apiClient = axios.create({ baseURL, withCredentials: true });

// توكن الوصول (Access Token) بيتخزن في متغير جافاسكريبت عادي في الذاكرة بس - مش في
// localStorage/sessionStorage. لو حصلت ثغرة XSS في أي مكان بالتطبيق، السكريبت الخبيث
// مش هيقدر يقرأه من أي تخزين دائم لأنه أصلًا مش متخزن في حاجة قابلة للقراءة من كود تاني
// غير اللي في الصفحة الحالية، وبيتمسح تلقائيًا لو المستخدم عمل Refresh للصفحة أو قفلها.
// توكن التحديث (الأهم - صلاحيته أطول بكتير) بقى في كوكي httpOnly لا تقدر أي جافاسكريبت
// تقرأها خالص (راجع AuthController.SetRefreshTokenCookie في الباك اند)، فمحتاجينش نخزنه هنا إطلاقًا.
let accessToken: string | null = null;

export const tokenStorage = {
  getAccessToken: () => accessToken,
  setAccessToken: (token: string | null) => {
    accessToken = token;
  },
  clear: () => {
    accessToken = null;
  },
};

apiClient.interceptors.request.use((config) => {
  if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`;

  // هيدر مخصص بسيط: متصفح مش بيقدر يضيفه تلقائيًا في طلب Cross-Site "بسيط" (زي إرسال Form
  // عادي من موقع تاني) من غير Preflight، والـ Preflight ده الـ CORS عندنا هيرفضه لو الأصل
  // مش من ضمن الأصول المسموحة. الباك اند بيتحقق منه كحماية إضافية من CSRF على نقطتي
  // /auth/refresh-token و/auth/logout بعد ما بقوا معتمدين على كوكي بيتبعت تلقائيًا مع الطلب
  config.headers["X-Requested-With"] = "XMLHttpRequest";
  return config;
});

// عند انتهاء صلاحية الـ Access Token (401)، بنحاول نجدده مرة واحدة (السيرفر بيقرأ توكن
// التحديث من الكوكي httpOnly تلقائيًا - مش محتاجين نبعته إحنا خالص) قبل ما نضطر نطلع المستخدم من حسابه.
//
// مهم جدًا: توكن التحديث في الباك اند "single-use" (بيتعمله Revoke فور استخدامه - راجع
// RefreshTokenCommandHandler)، فلو حصل نداءين لـrefreshAccessToken بنفس الكوكي في نفس الوقت
// (زي إن React StrictMode في وضع التطوير بينادي useEffect بتاع AuthContext مرتين عند أول تحميل)،
// النداء التاني هياخد 401 حقيقي من السيرفر (لأن التوكن اتلغى بالفعل من النداء الأول)، وده كان
// بيمسح الـ accessToken اللي النداء الأول ظبطه لتوّه ويطلّع المستخدم من حسابه غلط بعد أي Reload.
// عشان كده لازم أي نداء لتجديد التوكن - سواء جاي من الـ interceptor أو من silentRefresh عند فتح
// التطبيق - يشارك نفس الـ Promise (لو فيه واحد شغال بالفعل) بدل ما كل نداء يبعت طلب مستقل لوحده
let refreshPromise: Promise<string | null> | null = null;
// آخر سبب فشل لمحاولة الـ refresh - بنستخدمه في الـ interceptor تحت عشان نفرّق بين فشل حقيقي
// للجلسة (401 وغيره -> نوّدي المستخدم لصفحة الدخول) وفشل مؤقت بسبب ضغط الطلبات (429 -> نسيبه يحاول تاني بعدين)
let lastRefreshFailureStatus: number | null = null;

async function refreshAccessToken(): Promise<string | null> {
  try {
    const { data } = await axios.post<{ accessToken: string }>(
      `${baseURL}/auth/refresh-token`,
      {},
      { withCredentials: true, headers: { "X-Requested-With": "XMLHttpRequest" } }
    );
    lastRefreshFailureStatus = null;
    accessToken = data.accessToken;
    return accessToken;
  } catch (err) {
    lastRefreshFailureStatus = axios.isAxiosError(err) ? (err.response?.status ?? null) : null;
    // 429 معناه إحنا استهلكنا سقف الطلبات مؤقتًا (مثلًا أكتر من تاب فاتح بيعملوا refresh في نفس
    // اللحظة) - ده مش معناه إن الجلسة نفسها باظت، فمنمسحش الـ token ومنودّيش المستخدم لصفحة الدخول
    // بالغلط. بنسيب accessToken القديم زي ما هو ونرجّع null بس عشان الطلب الحالي يفشل ويتعاد لاحقًا
    if (lastRefreshFailureStatus === 429) {
      return null;
    }
    accessToken = null;
    return null;
  }
}

// أي حد محتاج يجدد التوكن - سواء الـ interceptor أو silentRefresh - لازم يعدّي من هنا. لو فيه
// نداء تجديد شغال بالفعل، منبعتش نداء تاني للسيرفر خالص، بننضم لنفس الـ Promise ونستنى نتيجته
function requestRefresh(): Promise<string | null> {
  refreshPromise ??= refreshAccessToken().finally(() => {
    refreshPromise = null;
  });
  return refreshPromise;
}

// بتتنادى مرة واحدة عند فتح التطبيق (راجع AuthContext) عشان تحاول تسترجع جلسة موجودة من كوكي
// توكن التحديث (لو المستخدم مسجل دخول بالفعل من زيارة سابقة) من غير ما يحتاج يسجل دخول تاني -
// لازم لأن توكن الوصول في الذاكرة بيتمسح لوحده لو المستخدم عمل Refresh للصفحة. بتستخدم نفس
// الـ Promise المشترك عشان تتفادى تعارضها مع أي نداء تجديد تاني بيحصل في نفس اللحظة (زي StrictMode)
export const silentRefresh = requestRefresh;

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as (InternalAxiosRequestConfig & { _retry?: boolean }) | undefined;

    // منعًا لحلقة لا نهائية: لو نداء تجديد التوكن نفسه هو اللي فشل بـ401 (يعني مفيش جلسة نشطة
    // أصلًا)، منحاولش نجدده تاني - نسيب الخطأ يوصل زي ما هو
    const isRefreshCall = originalRequest?.url?.includes("/auth/refresh-token");

    if (error.response?.status === 401 && originalRequest && !originalRequest._retry && !isRefreshCall) {
      originalRequest._retry = true;

      const newToken = await requestRefresh();
      if (newToken) {
        originalRequest.headers.Authorization = `Bearer ${newToken}`;
        return apiClient(originalRequest);
      }

      // فشل التجديد فعلًا (401 يعني مفيش جلسة صالحة) - المستخدم لازم يسجل دخول تاني.
      // لو الفشل كان بسبب 429 (ضغط طلبات مؤقت) منطردوش المستخدم - نسيب الطلب الحالي يفشل بس
      if (lastRefreshFailureStatus !== 429) {
        window.location.href = "/login";
      }
    }

    return Promise.reject(error);
  }
);

// شكل موحّد لرسائل الأخطاء القادمة من الـ Backend (راجع ExceptionHandlingMiddleware)
export function getApiErrorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    // تجاوز حد الطلبات (Rate Limiting) - راجع AiGenerationPolicy/AiChatPolicy في Program.cs.
    // الرد الافتراضي لـ ASP.NET Core RateLimiter بيرجع 429 بجسم فاضي (مفيش "error" field)،
    // فمن غير الفحص ده هيظهر للمستخدم "حدث خطأ غير متوقع" غير الدقيق ومش مفيد في الحالة دي
    if (error.response?.status === 429) return "لقد تجاوزت الحد المسموح من الطلبات. حاول تاني بعد شوية.";

    const data = error.response?.data as { error?: unknown } | undefined;
    if (typeof data?.error === "string") return data.error;
    if (data?.error && typeof data.error === "object") {
      const firstKey = Object.keys(data.error)[0];
      const messages = (data.error as Record<string, string[]>)[firstKey];
      if (messages?.length) return messages[0];
    }
  }
  return "حدث خطأ غير متوقع. حاول مرة أخرى.";
}
