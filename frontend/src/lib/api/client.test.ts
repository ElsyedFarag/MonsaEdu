import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import axios from "axios";

// بنعمل mock لـ axios.post على مستوى الموديول (مش بنستخدم سيرفر حقيقي ولا MSW) عشان
// نتحكم بدقة في رد كل نداء منفصل (نجاح/فشل/429) ونتحقق كام مرة اتنادى فعليًا - وده بالظبط
// اللي محتاجينه لاختبار منطق "الطلب المشترك" (single-flight) وترتيب الأحداث
vi.mock("axios", async (importOriginal) => {
  const actual = await importOriginal<typeof import("axios")>();
  return {
    ...actual,
    default: {
      ...actual.default,
      post: vi.fn(),
      isAxiosError: actual.default.isAxiosError,
      create: actual.default.create,
    },
  };
});

describe("getApiErrorMessage", () => {
  it("يرجّع رسالة تجاوز حد الطلبات لخطأ 429", async () => {
    const { getApiErrorMessage } = await import("./client");
    const error = {
      isAxiosError: true,
      response: { status: 429, data: {} },
    };
    vi.spyOn(axios, "isAxiosError").mockReturnValue(true);

    expect(getApiErrorMessage(error)).toBe("لقد تجاوزت الحد المسموح من الطلبات. حاول تاني بعد شوية.");
  });

  it("يرجّع رسالة الخطأ النصية مباشرةً لو data.error نص", async () => {
    const { getApiErrorMessage } = await import("./client");
    vi.spyOn(axios, "isAxiosError").mockReturnValue(true);
    const error = {
      isAxiosError: true,
      response: { status: 400, data: { error: "البريد الإلكتروني مستخدم بالفعل" } },
    };

    expect(getApiErrorMessage(error)).toBe("البريد الإلكتروني مستخدم بالفعل");
  });

  it("ياخد أول رسالة لو data.error شكل ValidationProblemDetails (object فيه arrays)", async () => {
    const { getApiErrorMessage } = await import("./client");
    vi.spyOn(axios, "isAxiosError").mockReturnValue(true);
    const error = {
      isAxiosError: true,
      response: {
        status: 400,
        data: { error: { Password: ["كلمة المرور قصيرة جدًا", "لازم تحتوي على رقم"] } },
      },
    };

    expect(getApiErrorMessage(error)).toBe("كلمة المرور قصيرة جدًا");
  });

  it("يرجّع رسالة عامة لو مش خطأ axios أصلًا", async () => {
    const { getApiErrorMessage } = await import("./client");
    vi.spyOn(axios, "isAxiosError").mockReturnValue(false);

    expect(getApiErrorMessage(new Error("حاجة عشوائية"))).toBe("حدث خطأ غير متوقع. حاول مرة أخرى.");
  });

  it("يرجّع رسالة عامة لو axios error من غير data.error مفهوم", async () => {
    const { getApiErrorMessage } = await import("./client");
    vi.spyOn(axios, "isAxiosError").mockReturnValue(true);
    const error = { isAxiosError: true, response: { status: 500, data: {} } };

    expect(getApiErrorMessage(error)).toBe("حدث خطأ غير متوقع. حاول مرة أخرى.");
  });
});

describe("silentRefresh / tokenStorage", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  afterEach(() => {
    vi.resetModules();
  });

  it("عند نجاح التجديد، بيخزن التوكن الجديد ويرجّعه", async () => {
    const mockedPost = vi.mocked(axios.post);
    mockedPost.mockResolvedValueOnce({ data: { accessToken: "new-token-123" } });

    const { silentRefresh, tokenStorage } = await import("./client");
    const token = await silentRefresh();

    expect(token).toBe("new-token-123");
    expect(tokenStorage.getAccessToken()).toBe("new-token-123");
  });

  it("عند فشل التجديد بـ401، بيمسح التوكن ويرجّع null", async () => {
    const mockedPost = vi.mocked(axios.post);
    mockedPost.mockRejectedValueOnce({
      isAxiosError: true,
      response: { status: 401 },
    });
    vi.spyOn(axios, "isAxiosError").mockReturnValue(true);

    const { silentRefresh, tokenStorage } = await import("./client");
    tokenStorage.setAccessToken("old-token");

    const token = await silentRefresh();

    expect(token).toBeNull();
    expect(tokenStorage.getAccessToken()).toBeNull();
  });

  it("عند فشل التجديد بـ429، بيسيب التوكن القديم زي ما هو (مش انتهاء جلسة حقيقي)", async () => {
    const mockedPost = vi.mocked(axios.post);
    mockedPost.mockRejectedValueOnce({
      isAxiosError: true,
      response: { status: 429 },
    });
    vi.spyOn(axios, "isAxiosError").mockReturnValue(true);

    const { silentRefresh, tokenStorage } = await import("./client");
    tokenStorage.setAccessToken("still-valid-token");

    const token = await silentRefresh();

    expect(token).toBeNull();
    // الفرق الجوهري عن حالة الـ 401: التوكن القديم فضل زي ما هو، مش هيتم طرد المستخدم بالغلط
    expect(tokenStorage.getAccessToken()).toBe("still-valid-token");
  });

  it("نداءين متزامنين لـ silentRefresh بيشاركوا نفس نداء الشبكة (single-flight)", async () => {
    const mockedPost = vi.mocked(axios.post);
    let resolvePost!: (value: { data: { accessToken: string } }) => void;
    mockedPost.mockReturnValueOnce(
      new Promise((resolve) => {
        resolvePost = resolve;
      })
    );

    const { silentRefresh } = await import("./client");

    const call1 = silentRefresh();
    const call2 = silentRefresh();

    resolvePost({ data: { accessToken: "shared-token" } });

    const [token1, token2] = await Promise.all([call1, call2]);

    expect(token1).toBe("shared-token");
    expect(token2).toBe("shared-token");
    // النقطة الأهم: نداء شبكة واحد بس اتبعت، مش اتنين رغم إن silentRefresh اتنادت مرتين
    expect(mockedPost).toHaveBeenCalledTimes(1);
  });
});
