// @vitest-environment node
import { spawnSync } from "node:child_process";
import { mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { afterAll, describe, expect, test } from "vitest";

const dirs: string[] = [];

function run(files: Record<string, string>) {
  const dir = mkdtempSync(join(tmpdir(), "colors-"));
  dirs.push(dir);
  mkdirSync(join(dir, "styles"));
  for (const [name, content] of Object.entries(files)) {
    writeFileSync(join(dir, name), content);
  }
  return spawnSync(process.execPath, ["scripts/check-colors.mjs", dir], {
    encoding: "utf8",
  });
}

afterAll(() => {
  for (const dir of dirs) rmSync(dir, { recursive: true, force: true });
});

describe("check-colors", () => {
  test("reports hex, arbitrary and default palette colors with file:line", () => {
    const result = run({
      "a.tsx": [
        'const hex = "#1E5A8A";',
        'const arbitrary = "bg-[#fff]";',
        'const stock = "hover:bg-gray-500";',
      ].join("\n"),
    });
    expect(result.status).toBe(1);
    expect(result.stderr).toContain("a.tsx:1");
    expect(result.stderr).toContain("a.tsx:2");
    expect(result.stderr).toContain("a.tsx:3");
  });

  test.each([
    ["a.css", ".x { color: red; }"],
    ["a.css", ".x { border: 1px solid navy; }"],
    ["a.css", ".x { background: rgb(0 0 0); }"],
    ["a.css", ".x { color: hsl(0 0% 0%); }"],
    ["a.tsx", 'const s = { backgroundColor: "white" };'],
    ["a.tsx", '<path fill="black" />;'],
    ["a.tsx", 'const c = "text-[tomato]";'],
    ["a.tsx", 'const c = "text-white";'],
  ])("rejects %s: %s", (name, content) => {
    expect(run({ [name]: content }).status).toBe(1);
  });

  test("accepts token utilities and ignores the token file", () => {
    const result = run({
      "a.tsx": [
        'const c = "bg-accent-strong text-on-accent border-border-input";',
        '<a href="#main" />;',
        '<path fill="currentColor" stroke="none" />;',
        'const s = { color: "var(--text)", background: "transparent" };',
      ].join("\n"),
      "styles/tokens.css": ":root { --bg: #ffffff; }",
    });
    expect(result.stderr).toBe("");
    expect(result.status).toBe(0);
  });
});
