import { act } from "react";
import { createRoot } from "react-dom/client";
import { expect, test, vi } from "vitest";
import GlobalError from "@/app/global-error";

vi.mock("next/font/google", () => ({ Inter: () => ({ variable: "inter" }) }));

// Own file on purpose: global-error renders <html>, so it needs a clean
// document as its React root.
test("global-error.tsx hides technical detail and retries", () => {
  vi.stubGlobal("IS_REACT_ACT_ENVIRONMENT", true);
  const retry = vi.fn();
  // Next passes the thrown value as a prop: it must never be rendered
  const props = { retry, error: new Error("SECRET-STACK") };
  const root = createRoot(document);
  act(() => root.render(<GlobalError {...props} />));

  expect(document.documentElement.lang).toBe("it");
  expect(document.querySelector("h1")!.textContent).toBe(
    "Qualcosa non ha funzionato",
  );
  expect(document.documentElement.outerHTML).not.toContain("SECRET");
  expect(document.querySelector("a")!.getAttribute("href")).toBe("/");

  act(() => document.querySelector("button")!.click());
  expect(retry).toHaveBeenCalledTimes(1);
  act(() => root.unmount());
});
