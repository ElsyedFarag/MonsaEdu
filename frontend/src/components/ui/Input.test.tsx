import { describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { Input } from "./Input";

describe("Input", () => {
  it("بيربط الـ label بالـ input عن طريق name لو مفيش id صريح", () => {
    render(<Input label="البريد الإلكتروني" name="email" />);
    // getByLabelText بتفشل تلقائيًا لو htmlFor/id مش متطابقين - ده بالظبط اللي بنتأكد منه هنا
    // (مهم لإمكانية الوصول: قارئ الشاشة والضغط على الـ label لازم يوديك لحقل الإدخال الصحيح)
    expect(screen.getByLabelText("البريد الإلكتروني")).toBeInTheDocument();
  });

  it("بيستخدم id الصريح بدل name لو الاتنين موجودين", () => {
    render(<Input label="الاسم" name="fullName" id="custom-id" />);
    const input = screen.getByLabelText("الاسم");
    expect(input).toHaveAttribute("id", "custom-id");
  });

  it("بيعرض رسالة الخطأ لما تتبعت", () => {
    render(<Input label="كلمة المرور" name="password" error="كلمة المرور قصيرة جدًا" />);
    expect(screen.getByText("كلمة المرور قصيرة جدًا")).toBeInTheDocument();
  });

  it("مايعرضش رسالة خطأ لو مفيش error", () => {
    render(<Input label="الاسم" name="fullName" />);
    // مفيش أي عنصر span فيه نص خطأ لازم يتعرض
    expect(screen.queryByText(/error|خطأ/i)).not.toBeInTheDocument();
  });

  it("بينادي onChange عند الكتابة وبيعكس القيمة المكتوبة", async () => {
    const handleChange = vi.fn();
    const user = userEvent.setup();
    render(<Input label="الاسم" name="fullName" onChange={handleChange} />);

    const input = screen.getByLabelText("الاسم");
    await user.type(input, "أحمد");

    expect(handleChange).toHaveBeenCalled();
    expect(input).toHaveValue("أحمد");
  });
});
