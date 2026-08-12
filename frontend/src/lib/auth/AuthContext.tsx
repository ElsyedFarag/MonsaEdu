import { createContext, useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import { apiClient, silentRefresh, tokenStorage } from "../api/client";
import type {
  AuthUser,
  LoginPayload,
  LoginResult,
  RegisterParentPayload,
  RegisterResult,
  RegisterStudentPayload,
  RegisterTeacherPayload,
  SocialLoginResult,
} from "./types";

// ده مجرد نسخة "عرض" غير حساسة (اسم/أدوار) لتحسين تجربة الفتح الأول للتطبيق - مش بيتحكم في
// أي صلاحية فعلية ولا بيتستخدم كمصدر ثقة للمصادقة. المصدر الحقيقي الوحيد هو نجاح silentRefresh()
// (يعني وجود كوكي توكن تحديث httpOnly صالح على السيرفر) - راجع الشرح في useEffect تحت
const USER_STORAGE_KEY = "monsaedu_user";

interface AuthContextValue {
  user: AuthUser | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (payload: LoginPayload) => Promise<LoginOutcome>;
  verifyTwoFactor: (userId: number, code: string) => Promise<AuthUser>;
  resendTwoFactorCode: (userId: number) => Promise<void>;
  registerStudent: (payload: RegisterStudentPayload) => Promise<AuthUser & { referralApplied: boolean }>;
  registerTeacher: (payload: RegisterTeacherPayload) => Promise<AuthUser>;
  registerParent: (payload: RegisterParentPayload) => Promise<AuthUser>;
  applySocialLoginSession: (result: SocialLoginResult) => AuthUser;
  logout: () => void;
  logoutAllDevices: () => Promise<void>;
}

// نتيجة محاولة الدخول: إما نجحت فورًا (user كامل)، أو الحساب محتاج كود 2FA أول (راجع
// verifyTwoFactor لإكمال الدخول بعدها بالـ userId ده بالظبط)
export type LoginOutcome = { requiresTwoFactor: true; userId: number } | { requiresTwoFactor: false; user: AuthUser };

// eslint-disable-next-line react-refresh/only-export-components
export const AuthContext = createContext<AuthContextValue | null>(null);

function persistUser(user: AuthUser) {
  localStorage.setItem(USER_STORAGE_KEY, JSON.stringify(user));
}

function readPersistedUser(): AuthUser | null {
  const stored = localStorage.getItem(USER_STORAGE_KEY);
  if (!stored) return null;
  try {
    return JSON.parse(stored) as AuthUser;
  } catch {
    return null;
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  // عند فتح التطبيق (أو عمل Refresh للصفحة)، توكن الوصول في الذاكرة بيكون اتمسح، فبنحاول
  // نسترجعه من كوكي توكن التحديث httpOnly (السيرفر هو اللي شايفها، مش إحنا) عن طريق silentRefresh().
  // لو نجحت، معناها فيه جلسة صالحة فعلًا فنستخدم بيانات المستخدم المحفوظة محليًا (لعرض فوري)،
  // ولو مش موجودة بنجيبها من /auth/me. لو فشلت، معناها مفيش جلسة نشطة فعلًا فنمسح أي بيانات قديمة
  useEffect(() => {
    let cancelled = false;

    async function restoreSession() {
      const newAccessToken = await silentRefresh();
      if (cancelled) return;

      if (!newAccessToken) {
        localStorage.removeItem(USER_STORAGE_KEY);
        setUser(null);
        setIsLoading(false);
        return;
      }

      const cached = readPersistedUser();
      if (cached) {
        setUser(cached);
        setIsLoading(false);
        return;
      }

      try {
        const { data } = await apiClient.get<{ userId: number; fullName: string; roles: AuthUser["roles"] }>(
          "/auth/me"
        );
        if (cancelled) return;
        const authUser: AuthUser = { userId: data.userId, fullName: data.fullName, roles: data.roles };
        persistUser(authUser);
        setUser(authUser);
      } catch {
        if (!cancelled) setUser(null);
      } finally {
        if (!cancelled) setIsLoading(false);
      }
    }

    restoreSession();
    return () => {
      cancelled = true;
    };
  }, []);

  const login = useCallback(async (payload: LoginPayload) => {
    const { data } = await apiClient.post<LoginResult>("/auth/login", payload);

    // لو الحساب محتاج 2FA، مفيش accessToken لسه - منسجّلش دخول، بس نرجّع الـ userId عشان
    // شاشة الدخول تعرض خطوة كتابة الكود (راجع verifyTwoFactor تحت)
    if (data.requiresTwoFactor || !data.accessToken) {
      return { requiresTwoFactor: true, userId: data.userId } as const;
    }

    tokenStorage.setAccessToken(data.accessToken);
    const authUser: AuthUser = { userId: data.userId, fullName: data.fullName, roles: data.roles };
    persistUser(authUser);
    setUser(authUser);
    return { requiresTwoFactor: false, user: authUser } as const;
  }, []);

  // إكمال الدخول بعد كتابة كود الـ 2FA الصحيح - نفس منطق login() العادي بالظبط بمجرد ما يوصل توكن حقيقي
  const verifyTwoFactor = useCallback(async (userId: number, code: string) => {
    const { data } = await apiClient.post<LoginResult>("/auth/verify-2fa", { userId, code });
    tokenStorage.setAccessToken(data.accessToken!);
    const authUser: AuthUser = { userId: data.userId, fullName: data.fullName, roles: data.roles };
    persistUser(authUser);
    setUser(authUser);
    return authUser;
  }, []);

  const resendTwoFactorCode = useCallback(async (userId: number) => {
    await apiClient.post("/auth/resend-2fa", { userId });
  }, []);

  const registerStudent = useCallback(async (payload: RegisterStudentPayload) => {
    const { data } = await apiClient.post<RegisterResult>("/auth/register", payload);
    tokenStorage.setAccessToken(data.accessToken);
    const authUser: AuthUser = { userId: data.userId, fullName: payload.fullName, roles: ["Student"] };
    persistUser(authUser);
    setUser(authUser);
    return { ...authUser, referralApplied: data.referralApplied };
  }, []);

  const registerTeacher = useCallback(async (payload: RegisterTeacherPayload) => {
    const { data } = await apiClient.post<RegisterResult>("/auth/register-teacher", payload);
    tokenStorage.setAccessToken(data.accessToken);
    const authUser: AuthUser = { userId: data.userId, fullName: payload.fullName, roles: ["Teacher"] };
    persistUser(authUser);
    setUser(authUser);
    return authUser;
  }, []);

  const registerParent = useCallback(async (payload: RegisterParentPayload) => {
    const { data } = await apiClient.post<RegisterResult>("/auth/register-parent", payload);
    tokenStorage.setAccessToken(data.accessToken);
    const authUser: AuthUser = { userId: data.userId, fullName: payload.fullName, roles: ["Parent"] };
    persistUser(authUser);
    setUser(authUser);
    return authUser;
  }, []);

  // بيتنادى بعد ما SocialLoginButtons يتأكد إن النتيجة اكتملت (مش محتاجة استكمال بيانات) - بيخزن
  // توكن الوصول والمستخدم بنفس طريقة باقي دوال تسجيل الدخول (توكن التحديث وصل بالفعل في كوكي httpOnly
  // مع نفس الاستجابة)، من غير ما يعمل أي نداء API إضافي بنفسه
  const applySocialLoginSession = useCallback((result: SocialLoginResult): AuthUser => {
    if (!result.accessToken || !result.userId || !result.fullName || !result.roles) {
      throw new Error("نتيجة تسجيل الدخول غير مكتملة.");
    }
    tokenStorage.setAccessToken(result.accessToken);
    const authUser: AuthUser = { userId: result.userId, fullName: result.fullName, roles: result.roles };
    persistUser(authUser);
    setUser(authUser);
    return authUser;
  }, []);

  const logout = useCallback(() => {
    // بنستخدم best-effort هنا: نمسح حالة المستخدم محليًا على طول من غير ما ننتظر رد السيرفر،
    // لكن برضو نبعت طلب الإلغاء الفعلي عشان الرمز يتلغي من قاعدة البيانات ومن الكوكي مش بس من الذاكرة.
    // مش محتاجين نبعت أي توكن يدويًا - كوكي توكن التحديث بتتبعت تلقائيًا مع الطلب (withCredentials)
    apiClient.post("/auth/logout").catch(() => {
      // تجاهل أي فشل - المستخدم لازم يتقفل له الحساب محليًا في كل الأحوال
    });
    tokenStorage.clear();
    localStorage.removeItem(USER_STORAGE_KEY);
    setUser(null);
  }, []);

  // تسجيل الخروج من كل الأجهزة - بيلغي كل الجلسات على السيرفر، وبعدين بيقفل الجلسة الحالية محليًا برضو
  const logoutAllDevices = useCallback(async () => {
    await apiClient.post("/auth/logout-all");
    tokenStorage.clear();
    localStorage.removeItem(USER_STORAGE_KEY);
    setUser(null);
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isAuthenticated: !!user,
      isLoading,
      login,
      verifyTwoFactor,
      resendTwoFactorCode,
      registerStudent,
      registerTeacher,
      registerParent,
      applySocialLoginSession,
      logout,
      logoutAllDevices,
    }),
    [
      user,
      isLoading,
      login,
      verifyTwoFactor,
      resendTwoFactorCode,
      registerStudent,
      registerTeacher,
      registerParent,
      applySocialLoginSession,
      logout,
      logoutAllDevices,
    ]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
