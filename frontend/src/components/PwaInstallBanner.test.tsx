import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { PwaInstallBanner } from "./PwaInstallBanner";
import "../lib/i18n/i18n";

function fireBeforeInstallPrompt(promptSpy = vi.fn().mockResolvedValue(undefined)) {
  const event = new Event("beforeinstallprompt", { cancelable: true }) as Event & {
    prompt: () => Promise<void>;
    userChoice: Promise<{ outcome: "accepted" | "dismissed" }>;
  };
  event.prompt = promptSpy;
  event.userChoice = Promise.resolve({ outcome: "accepted" });
  act(() => {
    window.dispatchEvent(event);
  });
  return promptSpy;
}

describe("PwaInstallBanner", () => {
  beforeEach(() => {
    localStorage.clear();
  });

  afterEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
  });

  it("مبيظهرش حاجة قبل ما المتصفح يطلق beforeinstallprompt", () => {
    render(<PwaInstallBanner />);
    expect(screen.queryByText("ثبّت التطبيق على جهازك")).not.toBeInTheDocument();
  });

  it("بيظهر زرار التثبيت لما المتصفح يدعم beforeinstallprompt، وبينادي prompt() عند الضغط", async () => {
    const promptSpy = vi.fn().mockResolvedValue(undefined);
    render(<PwaInstallBanner />);

    fireBeforeInstallPrompt(promptSpy);

    expect(await screen.findByText("ثبّت التطبيق على جهازك")).toBeInTheDocument();
    const installBtn = screen.getByRole("button", { name: "تثبيت" });

    const user = userEvent.setup();
    await user.click(installBtn);

    expect(promptSpy).toHaveBeenCalledTimes(1);
  });

  it("زرار الإغلاق بيخفي البانر ويحفظ التفضيل في localStorage عشان مايظهرش تاني", async () => {
    render(<PwaInstallBanner />);
    fireBeforeInstallPrompt();
    await screen.findByText("ثبّت التطبيق على جهازك");

    const user = userEvent.setup();
    await user.click(screen.getByRole("button", { name: "لأ، شكرًا" }));

    expect(screen.queryByText("ثبّت التطبيق على جهازك")).not.toBeInTheDocument();
    expect(localStorage.getItem("monsaedu_pwa_install_dismissed")).toBe("true");
  });

  it("مبيظهرش تاني في render جديد لو المستخدم قفله قبل كده", () => {
    localStorage.setItem("monsaedu_pwa_install_dismissed", "true");
    render(<PwaInstallBanner />);
    fireBeforeInstallPrompt();

    expect(screen.queryByText("ثبّت التطبيق على جهازك")).not.toBeInTheDocument();
  });
});
