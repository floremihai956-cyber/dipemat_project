import AxeBuilder from "@axe-core/playwright";
import { expect, test, type Page } from "@playwright/test";

const MISSING = "/percorso-inesistente";
const PAGES = ["/", MISSING];

// "networkidle" cannot be used: Next prefetches /sign-up and /accedi, which do
// not exist yet, and those requests never finish.
async function visit(page: Page, path: string) {
  await page.goto(path, { waitUntil: "load" });
  await page.evaluate(() => document.fonts.ready);
  await page.waitForTimeout(1000); // let late requests start
}

const bodyBackground = (page: Page) =>
  page.evaluate(() => getComputedStyle(document.body).backgroundColor);

const logoSource = (page: Page) =>
  page
    .getByRole("img", { name: "Dipemat Segreteria" })
    .evaluate((img: HTMLImageElement) => ({
      file: new URL(img.currentSrc).pathname,
      loaded: img.naturalWidth > 0,
    }));

test("home shows the two actions and the product name", async ({ page }) => {
  await page.goto("/");

  await expect(page.locator("html")).toHaveAttribute("lang", "it");
  await expect(page).toHaveTitle("Dipemat Segreteria");
  await expect(
    page.getByRole("img", { name: "Dipemat Segreteria" }),
  ).toBeVisible();
  await expect(page.getByRole("contentinfo")).toContainText(
    "Dipemat Segreteria",
  );
  await expect(page.getByRole("link", { name: "Sign up" })).toHaveAttribute(
    "href",
    "/sign-up",
  );
  await expect(page.getByRole("link", { name: "Accedi" })).toHaveAttribute(
    "href",
    "/accedi",
  );
  await expect(page.locator("input, select, textarea")).toHaveCount(0);
});

test("the first Tab reaches a skip link that moves to main", async ({
  page,
}) => {
  await page.goto("/");
  await page.keyboard.press("Tab");
  await expect(
    page.getByRole("link", { name: "Vai al contenuto" }),
  ).toBeFocused();
  await page.keyboard.press("Enter");
  await expect(page.getByRole("main")).toBeFocused();
});

test("an unknown path is a 404 in Italian", async ({ page }) => {
  const response = await page.goto(MISSING);

  expect(response?.status()).toBe(404);
  await expect(
    page.getByRole("heading", { name: "Pagina non trovata" }),
  ).toBeVisible();
  await expect(
    page.getByRole("link", { name: "Torna alla home" }),
  ).toHaveAttribute("href", "/");
});

test("the development showcase is not served", async ({ page }) => {
  expect((await page.goto("/dev/ui"))?.status()).toBe(404);
});

for (const path of PAGES) {
  test(`no horizontal scroll on ${path}`, async ({ page }) => {
    await page.goto(path);
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth - window.innerWidth,
    );
    expect(overflow).toBeLessThanOrEqual(0);
  });

  test(`no third-party requests on ${path}`, async ({ page, baseURL }) => {
    const external: string[] = [];
    const fonts: string[] = [];
    page.on("request", (request) => {
      const url = new URL(request.url());
      if (url.origin !== new URL(baseURL!).origin) external.push(url.href);
      if (request.resourceType() === "font") fonts.push(url.pathname);
    });
    await visit(page, path);

    // covers fonts.googleapis.com and fonts.gstatic.com
    expect(external).toEqual([]);
    // Inter is really used, and served by this application
    expect(fonts.length).toBeGreaterThan(0);
    for (const font of fonts) expect(font).toMatch(/^\/_next\/static\//);
    expect(
      await page.evaluate(() => getComputedStyle(document.body).fontFamily),
    ).toMatch(/Inter.*system-ui/);
  });

  for (const colorScheme of ["light", "dark"] as const) {
    test(`axe: no serious violations on ${path} (${colorScheme})`, async ({
      page,
    }) => {
      await page.emulateMedia({ colorScheme });
      await page.goto(path);
      const { violations } = await new AxeBuilder({ page }).analyze();
      expect(
        violations
          .filter((v) => v.impact === "serious" || v.impact === "critical")
          .map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(" ")}`),
      ).toEqual([]);
    });
  }
}

test("theme and logo follow the system, also at runtime", async ({ page }) => {
  await page.emulateMedia({ colorScheme: "light" });
  await page.goto("/");
  const light = await bodyBackground(page);
  expect(await logoSource(page)).toEqual({
    file: "/brand/logo.svg",
    loaded: true,
  });

  // no reload: the open page must switch
  await page.emulateMedia({ colorScheme: "dark" });
  await expect.poll(() => bodyBackground(page)).not.toBe(light);
  await expect
    .poll(() => logoSource(page))
    .toEqual({ file: "/brand/logo-dark.svg", loaded: true });
});

test("a dark first load never requests the light logo", async ({ page }) => {
  const logos: string[] = [];
  page.on("request", (request) => {
    const { pathname } = new URL(request.url());
    if (pathname.startsWith("/brand/")) logos.push(pathname);
  });
  await page.emulateMedia({ colorScheme: "dark" });
  await visit(page, "/");
  expect(logos).toEqual(["/brand/logo-dark.svg"]);
});

test("the site icon is the logo mark", async ({ page, request }) => {
  await page.goto("/");
  const href = await page.locator('link[rel="icon"]').getAttribute("href");
  expect(href).toMatch(/^\/icon\.svg/);
  const icon = await request.get(href!);
  expect(icon.ok()).toBe(true);
  expect(await icon.text()).toContain('aria-label="Dipemat Segreteria"');
});
