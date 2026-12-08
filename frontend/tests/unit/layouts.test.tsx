import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, test, vi } from "vitest";
import ErrorPage from "@/app/error";
import { PortalShell } from "@/components/layout/PortalShell";
import { PublicShell } from "@/components/layout/PublicShell";

vi.mock("next/font/google", () => ({ Inter: () => ({ variable: "inter" }) }));

describe("PublicShell", () => {
  test("has one header with the logo, one main and one footer", () => {
    render(<PublicShell>contenuto</PublicShell>);
    expect(screen.getAllByRole("banner")).toHaveLength(1);
    expect(screen.getAllByRole("main")).toHaveLength(1);
    expect(screen.getAllByRole("contentinfo")).toHaveLength(1);
    expect(
      screen.getByRole("banner").querySelector("img")!.getAttribute("alt"),
    ).toBe("Dipemat Segreteria");
    expect(screen.getByRole("contentinfo").textContent).toBe(
      `© ${new Date().getFullYear()} Dipemat Segreteria · Privacy · Assistenza`,
    );
  });

  test("the first focusable element skips to the main content", async () => {
    render(<PublicShell>contenuto</PublicShell>);
    await userEvent.tab();
    const link = screen.getByRole("link", { name: "Vai al contenuto" });
    expect(document.activeElement).toBe(link);
    expect(link.getAttribute("href")).toBe("#main");
    expect(screen.getByRole("main").id).toBe("main");
    expect(screen.getByRole("main").getAttribute("tabindex")).toBe("-1");
  });
});

describe("PortalShell", () => {
  test("shows the user name and a keyboard-reachable Esci", async () => {
    const onSignOut = vi.fn();
    render(
      <PortalShell userName="Mario Rossi" onSignOut={onSignOut}>
        contenuto
      </PortalShell>,
    );
    expect(screen.getByRole("banner").textContent).toContain("Mario Rossi");
    await userEvent.tab();
    await userEvent.tab();
    const signOut = screen.getByRole("button", { name: "Esci" });
    expect(document.activeElement).toBe(signOut);
    await userEvent.keyboard("{Enter}");
    expect(onSignOut).toHaveBeenCalledTimes(1);
  });
});

// Next passes the thrown value as a prop: it must never be rendered
const thrown = new Error("SECRET-STACK");

function expectGenericError() {
  expect(screen.getByRole("heading").textContent).toBe(
    "Qualcosa non ha funzionato",
  );
  expect(document.documentElement.outerHTML).not.toContain("SECRET");
  expect(screen.getByRole("link", { name: "Torna alla home" })).toHaveProperty(
    "pathname",
    "/",
  );
}

describe("error boundaries", () => {
  test("error.tsx hides technical detail and retries", async () => {
    const retry = vi.fn();
    const props = { retry, error: thrown };
    render(<ErrorPage {...props} />);
    expectGenericError();
    await userEvent.click(screen.getByRole("button", { name: "Riprova" }));
    expect(retry).toHaveBeenCalledTimes(1);
  });
});
