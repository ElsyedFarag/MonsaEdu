import { describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { Button } from "./Button";

describe("Button", () => {
  it("بيعرض النص اللي جواه", () => {
    render(<Button>سجّل الآن</Button>);
    expect(screen.getByRole("button", { name: "سجّل الآن" })).toBeInTheDocument();
  });

  it("بينادي onClick عند الضغط", async () => {
    const handleClick = vi.fn();
    const user = userEvent.setup();
    render(<Button onClick={handleClick}>اضغط هنا</Button>);

    await user.click(screen.getByRole("button", { name: "اضغط هنا" }));

    expect(handleClick).toHaveBeenCalledTimes(1);
  });

  it("بيكون معطّل ولا بينادي onClick وهو في isLoading", async () => {
    const handleClick = vi.fn();
    const user = userEvent.setup();
    render(
      <Button isLoading onClick={handleClick}>
        جارٍ الحفظ
      </Button>
    );

    const button = screen.getByRole("button", { name: "جارٍ الحفظ" });
    expect(button).toBeDisabled();

    await user.click(button);
    expect(handleClick).not.toHaveBeenCalled();
  });

  it("بيحترم disabled صراحةً حتى لو isLoading مش مفعّلة", () => {
    render(<Button disabled>غير متاح</Button>);
    expect(screen.getByRole("button", { name: "غير متاح" })).toBeDisabled();
  });

  it("بيمرر أي props إضافية زي type='submit'", () => {
    render(<Button type="submit">إرسال</Button>);
    expect(screen.getByRole("button", { name: "إرسال" })).toHaveAttribute("type", "submit");
  });
});
