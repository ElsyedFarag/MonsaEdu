import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor, act } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useWishlist } from "./useWishlist";
import { wishlistStore } from "./wishlistStore";

vi.mock("../api/wishlist", () => ({
  addToWishlist: vi.fn().mockResolvedValue(undefined),
  removeFromWishlist: vi.fn().mockResolvedValue(undefined),
}));

// component تجريبي بسيط بيعدّ كام مرة اتعمله render، عشان نقدر نتحقق فعليًا إن كارت متجاوبش
// لتغيير حصل في كارت تاني - مش بس نتأكد من القيمة النهائية الصحيحة
function WishlistProbe({ courseId, renderCounter }: { courseId: number; renderCounter: { count: number } }) {
  renderCounter.count += 1;
  const { isWishlisted, toggle } = useWishlist(courseId);
  return (
    <div>
      <span data-testid={`status-${courseId}`}>{String(isWishlisted)}</span>
      <button onClick={() => toggle()}>toggle-{courseId}</button>
    </div>
  );
}

describe("wishlistStore + useWishlist (إصلاح مشكلة التقطع في شبكة الكروت)", () => {
  beforeEach(() => {
    wishlistStore.setIds(new Set());
  });

  afterEach(() => {
    wishlistStore.setIds(new Set());
    vi.clearAllMocks();
  });

  it("الضغط على قلب كارت واحد مابيسببش إعادة رندر لكارت تاني مشترك في courseId مختلف", async () => {
    const counterA = { count: 0 };
    const counterB = { count: 0 };
    const user = userEvent.setup();

    render(
      <>
        <WishlistProbe courseId={1} renderCounter={counterA} />
        <WishlistProbe courseId={2} renderCounter={counterB} />
      </>
    );

    const rendersBeforeToggle = { a: counterA.count, b: counterB.count };

    await user.click(screen.getByRole("button", { name: "toggle-1" }));

    await waitFor(() => expect(screen.getByTestId("status-1")).toHaveTextContent("true"));

    // الكارت اللي اتدوس عليه (1) لازم يكون اتعمله رندر تاني (اتغيّرت حالته فعليًا)
    expect(counterA.count).toBeGreaterThan(rendersBeforeToggle.a);
    // الكارت التاني (2) - اللي حالته ماتغيّرتش - المفروض يفضل نفس عدد الرندرات بالظبط،
    // ده بالظبط اللي كان بيحصل غلط في التصميم القديم (Context مشترك كان بيرندر الكل)
    expect(counterB.count).toBe(rendersBeforeToggle.b);
    expect(screen.getByTestId("status-2")).toHaveTextContent("false");
  });

  it("تحديث Optimistic فوري: الحالة بتتغيّر قبل ما رد الـ API يوصل", async () => {
    const { addToWishlist } = await import("../api/wishlist");
    let resolveAdd!: () => void;
    vi.mocked(addToWishlist).mockReturnValueOnce(
      new Promise((resolve) => {
        resolveAdd = resolve;
      })
    );

    const counter = { count: 0 };
    const user = userEvent.setup();
    render(<WishlistProbe courseId={5} renderCounter={counter} />);

    await user.click(screen.getByRole("button", { name: "toggle-5" }));

    // الحالة اتغيّرت فورًا من غير استنى رد السيرفر
    expect(screen.getByTestId("status-5")).toHaveTextContent("true");

    await act(async () => {
      resolveAdd();
    });
    await waitFor(() => expect(addToWishlist).toHaveBeenCalledWith(5));
  });

  it("لو نداء الـ API فشل، الحالة بترجع للوضع القديم تاني (Rollback)", async () => {
    const { addToWishlist } = await import("../api/wishlist");
    let rejectAdd!: (err: Error) => void;
    vi.mocked(addToWishlist).mockReturnValueOnce(
      new Promise((_resolve, reject) => {
        rejectAdd = reject;
      })
    );

    const counter = { count: 0 };
    const user = userEvent.setup();
    render(<WishlistProbe courseId={9} renderCounter={counter} />);

    await user.click(screen.getByRole("button", { name: "toggle-9" }));
    expect(screen.getByTestId("status-9")).toHaveTextContent("true");

    await act(async () => {
      rejectAdd(new Error("network error"));
    });
    await waitFor(() => expect(screen.getByTestId("status-9")).toHaveTextContent("false"));
  });
});
