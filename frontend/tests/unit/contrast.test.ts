// @vitest-environment node
import { readFileSync } from "node:fs";
import { describe, expect, test } from "vitest";

// Reads the real token file, so code and documentation cannot drift apart.
const css = readFileSync("src/styles/tokens.css", "utf8").replace(
  /\/\*[\s\S]*?\*\//g,
  "",
);

const darkStart = css.indexOf("@media (prefers-color-scheme: dark)");

function parse(block: string): Record<string, string> {
  return Object.fromEntries(
    [...block.matchAll(/--([\w-]+):\s*(#[0-9a-f]{6})\s*;/gi)].map((m) => [
      m[1]!,
      m[2]!,
    ]),
  );
}

const light = parse(css.slice(0, darkStart));
const themes = {
  light,
  dark: { ...light, ...parse(css.slice(darkStart)) },
};

function luminance(hex: string) {
  const [r, g, b] = [1, 3, 5].map((i) => {
    const c = parseInt(hex.slice(i, i + 2), 16) / 255;
    return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  }) as [number, number, number];
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function ratio(a: string, b: string) {
  const [hi, lo] = [luminance(a), luminance(b)].sort((x, y) => y - x) as [
    number,
    number,
  ];
  return (hi + 0.05) / (lo + 0.05);
}

type Pair = [foreground: string, background: string];

const onPage = (fg: string): Pair[] =>
  ["bg", "surface", "card"].map((bg) => [fg, bg]);

// token pairs used by the design system
const TEXT: Pair[] = [
  ...onPage("text"),
  ...onPage("text-muted"),
  ...onPage("accent-strong"),
  ...onPage("success-text"),
  ...onPage("danger"),
  ...onPage("warning-text"),
  ["on-accent", "accent-strong"],
  ["on-primary", "primary"],
  ["on-success", "success"],
  ["header-text", "header-bg"],
];

// input borders and the inner focus border (non-text, WCAG 1.4.11)
const NON_TEXT: Pair[] = [
  ...onPage("border-input"),
  ...onPage("danger"),
  ...onPage("accent-strong"),
];

// The focus border over the header: celeste in light, the dark header in dark
const FOCUS_ON_HEADER: Pair = ["accent-strong", "header-bg"];

// allowed only for bold text of 18.66px or more, light theme only (mockup p.2)
const LARGE_BOLD: Pair[] = [["accent-strong", "primary"]];

function check(theme: Record<string, string>, [fg, bg]: Pair, min: number) {
  const a = theme[fg];
  const b = theme[bg];
  expect(a, `missing token ${fg}`).toBeDefined();
  expect(b, `missing token ${bg}`).toBeDefined();
  expect(ratio(a!, b!), `${fg} on ${bg}`).toBeGreaterThanOrEqual(min);
}

describe.each(Object.entries(themes))("%s theme contrast", (_name, theme) => {
  test.each(TEXT)("text %s on %s is at least 4.5:1", (fg, bg) => {
    check(theme, [fg, bg], 4.5);
  });

  test.each([...NON_TEXT, FOCUS_ON_HEADER])(
    "non-text %s on %s is at least 3:1",
    (fg, bg) => {
      check(theme, [fg, bg], 3);
    },
  );
});

test.each(LARGE_BOLD)("light large bold %s on %s is at least 3:1", (fg, bg) => {
  check(themes.light, [fg, bg], 3);
});

test("light palette matches the approved mockup", () => {
  expect(themes.light).toMatchObject({
    bg: "#ffffff",
    surface: "#e8f4fa",
    primary: "#5bb8e0",
    "accent-strong": "#1e5a8a",
    text: "#2e3a45",
    success: "#4cc9a0",
    danger: "#c2413a",
    warning: "#b7791f",
  });
});
