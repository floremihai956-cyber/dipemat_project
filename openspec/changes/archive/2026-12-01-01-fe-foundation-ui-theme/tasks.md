# Tasks

## 1. Project scaffold and tooling

- [x] 1.1 Create `frontend/` with create-next-app at the latest stable Next.js (16.x): TypeScript, App Router, `src/` directory, Tailwind, ESLint, npm, alias `@/*`. Re-check the current Next, React and Tailwind versions and their licenses and note them in `frontend/README.md`. Verify `npm run dev` serves the starter page.
- [x] 1.2 Set `tsconfig.json` to `strict: true` and `noUncheckedIndexedAccess: true`. Add the scripts `typecheck` (`tsc --noEmit`), `format` and `format:check` (Prettier + `prettier-plugin-tailwindcss`), and `lint` (`eslint .`). Verify that `npm run typecheck` and `npm run lint` exit 0, and that an intentional type error makes `typecheck` exit non-zero.
- [x] 1.3 Add Vitest + jsdom + @testing-library/react + @testing-library/user-event with a `test` script and `tests/unit/` setup. Verify that a placeholder test passes with `npm test`.
- [x] 1.4 Add @playwright/test + @axe-core/playwright with an `e2e` script that builds and starts the production server (`webServer` in `playwright.config.ts`), and projects for 360×740 and 1280×800. Verify that `npm run e2e` runs a placeholder test against `next start`.
- [x] 1.5 Remove the starter content (default page, default `globals.css` colors, unused public assets). Verify that `npm run build` exits 0.

## 2. Design tokens and theme

- [x] 2.1 Create `src/styles/tokens.css` with the light `:root` and dark `@media (prefers-color-scheme: dark)` values from the design.md D2 table, plus `--radius-card`, `--radius-control` and `color-scheme: light dark`. Add a header comment marking the dark, danger and warning values "da confermare". Verify by reading the file against the D2 table.
- [x] 2.2 In `src/app/globals.css`, import the tokens and declare the Tailwind v4 `@theme` with `--color-*: initial` and one `--color-<token>` per token (including `header-text` and `on-success`), plus font and radius theme values. Set body background, text, 15–16px base size and line-height 1.5. Verify that `bg-accent-strong` generates CSS and `bg-red-500` does not (inspect the built CSS).
- [x] 2.3 Load Inter with `next/font/google` (self-hosted at build time) on `<html lang="it">`, with a `system-ui` fallback. Verify in the e2e smoke that no request goes to `fonts.googleapis.com` or `fonts.gstatic.com`.
- [x] 2.4 Write `scripts/check-colors.mjs` (design.md D3) and append it to `lint`. Add a unit test that runs the script on a fixture directory holding a hex literal, a `bg-[#fff]` and a `bg-gray-500`, and expects exit 1 with file:line. Verify that `npm run lint` passes on the real `src/`.
- [x] 2.5 Write `tests/unit/contrast.test.ts`, which parses `tokens.css` for both themes and asserts the WCAG ratio for each declared pair (text ≥ 4.5, input border ≥ 3, large bold ≥ 3). Verify that it passes and fails when a value is temporarily set to `#5BB8E0` text on `#FFFFFF`.

## 3. Branding assets

- [x] 3.1 Retire the previous `brand/logo.svg`, `brand/logo-dark.svg` and `brand/logo-mark.svg`; no copy is kept (decided on 2026-12-01). Verify that `brand/` holds only the files from 3.2.
- [x] 3.2 Create the provisional Dipemat Segreteria `brand/logo.svg`, `brand/logo-dark.svg` and `brand/logo-mark.svg` (design.md D6, `aria-label="Dipemat Segreteria"`, a comment "provvisorio – convertire in tracciati"). Verify that they open in a browser and that each is labelled "Dipemat Segreteria".
- [x] 3.3 Copy the logos to `frontend/public/brand/` and the mark to `frontend/src/app/icon.svg`. Verify that `/icon.svg` is linked in the page `<head>` after `npm run build && npm start`.

## 4. Base UI components (`src/components/ui`)

- [x] 4.1 Create the Icon set (info, check, warning, error, eye, eye-off, spinner) as inline SVG using `currentColor` and `aria-hidden`. Verify with a unit test that each icon renders without a color literal.
- [x] 4.2 Build Button (primary, secondary and ghost variants; `href` renders a link; `sending` adds disabled + `aria-busy` + Spinner + "Invio…"; focus ring per spec). Unit tests: a double click while sending calls `onClick` at most once, and keyboard Enter/Space activates the button.
- [x] 4.3 Build TextField (label linked via `useId`, `hint`, `error` with `aria-invalid` + `aria-describedby`, pass-through `autoComplete`/`inputMode`, paste allowed). Unit tests: the error is linked, a label click focuses the input, and paste is not prevented.
- [x] 4.4 Build PasswordField on top of TextField, with a show/hide toggle (`aria-pressed`, Italian name "Mostra password"/"Nascondi password", focus stays on the toggle). Unit tests: toggle state and input type switch.
- [x] 4.5 Build CodeField (single input, `inputMode="numeric"`, `autoComplete="one-time-code"`, keeps digits only, max 6). Unit tests: pasting "482913" and "482 913" both give "482913", and letters are dropped.
- [x] 4.6 Build Alert (info/success/warning/error with icon + text; `live` prop → `role="status"` or `role="alert"`; warning text uses `warning-text`). Unit tests: role per type when live, no role when static, and the icon is present for every type.
- [x] 4.7 Build Card (`default` white on surface, `section` surface on bg, `--radius-card`, thin border), Spinner (`role="status"`, label "Caricamento"), Stepper (`aria-current="step"`, completed marked with a check icon + visually-hidden "completato") and Badge (neutral, active, confirmed menta with `on-success` color). Unit tests for the Stepper current/completed state and the Spinner name.
- [x] 4.8 Export all components from `src/components/ui/index.ts` and add a dev-only `/dev/ui` showcase page that returns `notFound()` in production. Verify manually in both schemes and by keyboard; verify `/dev/ui` is 404 after `npm run build && npm start`.

## 5. Texts, layouts and pages

- [x] 5.1 Create `src/lib/texts/it.ts` holding all copy for this change (home, footer, skip link, 404, error, component labels). Verify by grep that components in this change take visible text from `texts` and not from inline literals.
- [x] 5.2 Build Logo (a `<picture>` with a dark `<source>`, alt "Dipemat Segreteria"), SkipLink ("Vai al contenuto" → `#main`), PublicHeader (`header-bg`), Footer ("© {year} Dipemat Segreteria · Privacy · Assistenza") and the `(public)` layout. Verify with a unit test that a single header, main and footer landmark render.
- [x] 5.3 Build PortalHeader (logo, user name slot, "Esci" button prop) and the `(portal)` layout shell, with no access logic. Verify with a unit test that the name and "Esci" render and that "Esci" is focusable.
- [x] 5.4 Build the home page `/` in `(public)`: the eyebrow, title, presentation, "Sign up" → `/sign-up` and "Accedi" → `/accedi`, the two feature cards (the mockup's third card, "Più utenti", is dropped: plans do not limit users), and the decorative "Oggi" agenda preview using the confirmed Badge. Desktop is a two-column layout; mobile stacks. Verify visually at 360 and 1200px in both schemes.
- [x] 5.5 Build `not-found.tsx` ("Pagina non trovata", explanation, "Torna alla home", public layout). Verify that `curl -I` on an unknown path returns 404 against `next start`.
- [x] 5.6 Build `error.tsx` ("Qualcosa non ha funzionato", "Riprova" → `retry()`, "Torna alla home", never `error.message`) and `global-error.tsx` (own `<html lang="it">`, imports `globals.css`). Unit tests: render with `new Error("SECRET-STACK")`, assert that the text is absent and that "Riprova" calls the `retry` spy.

## 6. API routing and local development

- [x] 6.1 In `next.config.ts`, read the server-only `BACKEND_URL`. When it is set, add the rewrite `/api/:path*` → `${BACKEND_URL}/api/:path*`; when it is not, log one warning that names the variable. Verify that, with a stub HTTP server on a local port as `BACKEND_URL`, `GET /api/v1/health` through `next start` returns the stub's body, and that without the variable pages still render.
- [x] 6.2 Add `frontend/.env.example` with `BACKEND_URL` (description + dev value, no secrets). Verify that every `process.env.*` read in `frontend/` (grep) appears in the example.
- [x] 6.3 Add the `dev:https` script (`next dev --experimental-https`) and document the one-time mkcert trust step on Windows in `frontend/README.md`. Verify that `https://localhost:3000` loads as a secure context (`window.isSecureContext === true`).
- [x] 6.4 Add a post-build check script (run in `e2e` or as `check:bundle`) that greps `.next/static` for the configured `BACKEND_URL` value, and fails on a match. Verify that it passes on the real build and fails when a client file includes the string.

## 7. Integration checks

- [x] 7.1 Write the Playwright `tests/e2e/smoke.spec.ts`: home has both links with the right `href`s, and its title, logo name and footer show "Dipemat Segreteria"; an unknown path gives 404 and the not-found copy; at 360px, `document.documentElement.scrollWidth <= innerWidth` on `/` and 404; with emulated `colorScheme: 'dark'`, body background and the visible logo source switch; axe shows no serious or critical violations on `/` and 404 in both schemes; there are no third-party requests. Verify that `npm run e2e` is green.
- [x] 7.2 Run the full gate `npm run lint && npm run typecheck && npm test && npm run build && npm run e2e` and record the commands, counts and results in the change report. Take desktop (1280) and mobile (360) screenshots of `/` and 404 in light and dark themes. List what was not verified (for example, the real backend health check if the backend is not yet running).
- [x] 7.3 Write the `frontend/README.md` sections on scripts, environment, HTTPS dev, token rules (no color literals; where tokens live; "da confermare" values) and the component list. Verify that the documented commands run as written.

## Workflow follow-up

- Joint check with backend `01-foundation-db-tenants` ("Avvio e health") once the backend is running: set `BACKEND_URL` and confirm that `/api/v1/health` is proxied.
- Archive the change after review.
