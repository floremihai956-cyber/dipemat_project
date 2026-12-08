# Design

## Context

The project is greenfield: at proposal time the repository held only the documents (`ANALISI.md`, `PROMPT_FRONTEND_NEXTJS.md`, the mockup PDF) and `brand/`, with no `frontend/` directory. The visual source of truth is `Dipemat_Segreteria_Mockup_fase1.pdf`, pages 2–6, which ANALISI.md §13 summarizes. Versions on 2026-12-01: Node 24.13, npm 11.6, Next.js 16.4.6 (latest), Tailwind CSS 4.3.5. In Next 16, "middleware" is called "proxy". See proposal.md for motivation and the specs for the requirements.

## Goals / Non-Goals

**Goals:**
- A project layout and conventions that modules 1.1–1.5 and phases 2–8 extend without restructuring.
- Theme correctness enforced by tooling (token-only colors, contrast test), not by review alone.
- Zero theme or logo flash, with no client JavaScript needed for theming.

**Non-Goals:**
- No theme toggle UI; the system preference is the only source.
- No component library (Radix, shadcn and similar). There are 9 components, kept small and owned.
- No i18n framework. The UI is Italian only, and one typed text module is enough.
- No CSP or security headers here; they come in `15-fe-release-hardening`. The only exception is that nothing in this change may load third-party resources.

## Decisions

### D1 — Project layout
```
frontend/
  src/app/            layout.tsx, page.tsx, not-found.tsx, error.tsx, global-error.tsx,
                      icon.svg, globals.css, (public)/…, (portal)/layout.tsx
  src/components/ui/  Button, TextField, PasswordField, CodeField, Alert, Card,
                      Spinner, Stepper, Badge, Icon (inline SVG set), index.ts
  src/components/layout/  PublicHeader, PortalHeader, Footer, Logo, SkipLink
  src/lib/texts/it.ts      central Italian copy (typed `as const` object)
  src/styles/tokens.css    the ONLY file allowed to contain color literals
  public/brand/            copies of brand/*.svg used at runtime
  tests/unit/, tests/e2e/
  scripts/check-colors.mjs
```
Route groups `(public)` and `(portal)` let later modules add pages to the right shell without changing URLs. The mockup refers to `components/ui` and `lib/…`; we use a `src/` root, and the `@/` alias maps to `src/`.

*Alternative:* no `src/` directory. Rejected because it mixes config files with app code at the top level.

### D2 — Tokens: CSS variables plus a Tailwind v4 `@theme`, default palette disabled
`tokens.css` declares raw values in `:root` and overrides them in `@media (prefers-color-scheme: dark) { :root { … } }`. Tailwind runs through `@tailwindcss/postcss` (not the Turbopack loader of the 16.4 template). `globals.css` then runs `@theme inline { --color-*: initial; --color-bg: var(--bg); … }`. This removes every stock Tailwind color, so only token utilities (`bg-bg`, `text-text`, `bg-accent-strong`…) exist. `color-scheme: light dark` is set so that native controls and scrollbars follow the theme.

Token set (all pairs verified ≥ 4.5:1 for text, ≥ 3:1 for input borders):

| Token | Light | Dark (da confermare) | Use |
|---|---|---|---|
| `bg` | `#FFFFFF` | `#0E1E2B` | page |
| `surface` | `#E8F4FA` | `#15293A` | sections, section cards |
| `card` | `#FFFFFF` | `#15293A` | card on surface page |
| `primary` | `#5BB8E0` | `#5BB8E0` | header, icons, focus ring |
| `on-primary` | `#2E3A45` | `#0E1E2B` | text on a primary fill (5.2 / 7.6) |
| `accent-strong` | `#1E5A8A` | `#5BB8E0` | primary buttons, titles |
| `on-accent` | `#FFFFFF` | `#0E1E2B` | button label (7.3 / 7.6) |
| `text` | `#2E3A45` | `#E8F4FA` | body text |
| `text-muted` | `#556574` | `#A9BDCC` | help text |
| `border` | `#C9DCE8` | `#26405A` | decorative only |
| `border-input` | `#6F8090` | `#7D93A6` | field borders (≥ 3:1) |
| `success` | `#4CC9A0` | `#4CC9A0` | menta fill (badge "confermato", with `on-success`) |
| `on-success` | `#2E3A45` | `#0E1E2B` | text on menta (`text` would be unreadable in dark) |
| `success-text` | `#1F7A5C` | `#4CC9A0` | success text/icon |
| `danger` | `#C2413A` | `#F08A82` | error text, border, icon |
| `warning` | `#B7791F` | `#E3B25A` | warning border/icon only (3.6:1 on white) |
| `warning-text` | `#8A5A12` | `#E3B25A` | warning text |
| `header-bg` | `#5BB8E0` | `#15293A` | public/portal header |
| `header-text` | `#2E3A45` | `#E8F4FA` | text on the header (the dark header is not a primary fill) |

Corner radius tokens: `--radius-card: 14px` (from the mockup) and `--radius-control: 10px` (our assumption; the mockup does not set it).

*Alternative:* `data-theme` attribute toggled by a script. Rejected: it needs blocking JS to avoid a flash, and no toggle is required.

### D3 — Enforcing "token-only colors"
`scripts/check-colors.mjs` runs as part of `npm run lint`. It scans `src/**/*.{ts,tsx,css}` (excluding `src/styles/tokens.css` and `src/app/icon.svg`) for these patterns:
- hex literals;
- `rgb(`, `rgba(`, `hsl(`, `oklch(`;
- Tailwind arbitrary color values such as `bg-[#…]`.

It exits 1 with file and line for each hit. Default palette classes (`bg-red-500`) produce no CSS once D2 is in place, and the ESLint plugin `eslint-plugin-tailwindcss` is not reliable on v4. So the script also flags class tokens that match `(bg|text|border|ring|fill|stroke)-(slate|gray|zinc|neutral|stone|red|orange|amber|yellow|lime|green|emerald|teal|cyan|sky|blue|indigo|violet|purple|fuchsia|pink|rose)-\d{2,3}`.

### D4 — Contrast test
`tests/unit/contrast.test.ts` parses `tokens.css` for both themes and asserts the WCAG ratio for a declared list of pairs (the table above). The test reads the real CSS file, so the code and its documentation cannot drift apart.

### D5 — Logo without flash
Inline `<picture>` with `<source srcset="/brand/logo-dark.svg" media="(prefers-color-scheme: dark)">` and `<img src="/brand/logo.svg" alt="Dipemat Segreteria">`. This is pure HTML, so the correct variant loads on first paint. `next/image` is not needed for SVG. Favicon: `src/app/icon.svg` (a copy of the mark), using the Next file convention.

### D6 — Provisional Dipemat Segreteria logos
The brand files are rewritten to match the mockup:
- `logo.svg`: the mark plus the wordmark "Dipemat" (Inter 700, `#1E5A8A`) over "SEGRETERIA" (letter-spaced, `#2E3A45`);
- `logo-dark.svg`: the same, with `#E8F4FA` / `#5BB8E0`;
- `logo-mark.svg`: a rounded square in `#1E5A8A` with a white "D" and a celeste accent.

The previous logo files are not kept (decided on 2026-12-01). The text stays as SVG `<text>` until the definitive logo is converted to paths, the same caveat that ANALISI §13 already raised.

### D7 — Components
- These are plain React client or server components with no headless library. Interactive pieces (PasswordField toggle, CodeField sanitizer, Button sending state) are `"use client"`. Card, Badge, Alert (static) and Stepper are server-compatible.
- Every field takes `label`, `hint?`, `error?`, and ids come from `useId()`. Errors render with `id` and are linked via `aria-describedby`.
- `Button` supports `asChild`-less link rendering through an `href` prop, which renders `next/link`. Sending state means `disabled` plus `aria-busy` plus a Spinner plus a "Invio…" label. That double-click protection is part of the component contract, so forms in 1.2–1.4 get it for free.
- `CodeField` strips non-digits on input and paste, then caps the value at 6 digits.
- `Alert` renders `role="status"` (info/success) or `role="alert"` (error/warning) only when `live` is set. Static alerts are not live regions, which avoids announcements on page load.
- Icons are a small inline SVG set that uses `currentColor`, so they need no icon font and no external requests.

### D8 — Texts
`src/lib/texts/it.ts` exports a nested `const` object (`texts.home.title`, `texts.errors.generic.retry`…). Components import from it, and string literals in JSX are avoided by convention, checked in review. A lint rule for this would be noisy because of `aria-*` and `className`.

### D9 — Error boundaries
- `not-found.tsx` returns the public layout content. A catch-all is unnecessary because Next serves 404 for unknown routes.
- `error.tsx` (client) receives `retry` (stable since Next 16.3; unlike `reset()` it also re-fetches). It renders the generic copy and "Riprova" → `retry()`, and it never renders `error.message`. A reference code is shown only if `error.cause` carries a backend `referenceId`. That hook is wired in 1.1; in 1.0 the code is never shown.
- `global-error.tsx` renders its own `<html lang="it"><body>` and imports `globals.css`.

### D10 — `/api` rewrite and environment
`next.config.ts` reads `process.env.BACKEND_URL`, which is server-only (no `NEXT_PUBLIC_` prefix). When it is set, `rewrites()` returns `[{ source: '/api/:path*', destination: `${BACKEND_URL}/api/:path*` }]`. When it is unset, it returns `[]`, and `src/instrumentation.ts` logs a warning at server startup. Next stores rewrites in the build output, so for `next start` the variable must be set during `next build` (verified: set only at start, `/api` is not forwarded). A `proxy.ts` rewrite would read it at runtime; it is the alternative if one build must serve several backends. Rewrites are resolved on the server, so the URL never reaches the client bundle; a build-output grep in tests checks this.

In production, a reverse proxy may front both apps on the same domain. The rewrite is harmless there and can stay unset. `.env.example` lists `BACKEND_URL=http://localhost:5080`, the development port fixed by `01-foundation-db-tenants`.

### D11 — HTTPS dev
Script `dev:https` = `next dev --experimental-https`. Next generates a certificate with mkcert and installs it in the trust store on first run. The browser-facing origin is `https://localhost:3000`. The proxy hop to the backend can stay plain HTTP on localhost, which avoids Node rejecting the backend's self-signed certificate. Cookies are set by the backend through the rewrite, so the browser sees them on the HTTPS origin. Plain `dev` stays available.

### D12 — Tests and gates
- Vitest + jsdom + Testing Library cover the components and the contrast test.
- Playwright tests `smoke.spec.ts` against `next build && next start`. It covers: home links, 404 status, the 360px no-scroll check, emulating `colorScheme: 'dark'` and checking the logo variant, and axe (`@axe-core/playwright`) in both schemes.
- The error boundary is covered by a unit test that renders `error.tsx` and `global-error.tsx` directly with a fake error and a `retry` spy. No throwing route is added to the app (see Risks).
- `typecheck` = `next typegen && tsc --noEmit`, and `tsconfig` sets `strict: true` and `noUncheckedIndexedAccess: true`.

### D13 — Formatting and lint
The project uses `eslint` flat config with `eslint-config-next` (core-web-vitals + typescript), `prettier` with `prettier-plugin-tailwindcss`, and the scripts `format` / `format:check`. `lint` = `eslint . && node scripts/check-colors.mjs`.

### D14 — Template defaults not kept
The 16.4 template enables `cacheComponents` and `partialPrefetching`. They are left off: `cacheComponents` keeps component state across navigations, which conflicts with clearing data on sign-out in later modules.

## Risks / Trade-offs

- [Dark-theme, error and warning colors are not approved] → They are isolated in `tokens.css` and labelled "da confermare". The contrast test protects any replacement value.
- [Provisional SVG logo uses `<text>`, so it renders with the fallback font when Inter is missing] → It is acceptable for development and flagged for conversion to paths before release.
- [An error-page e2e test needs a throwing route that must not ship] → The error boundary is tested as a unit (rendering `error.tsx` with a fake error and a `retry` spy) instead of adding a production route. The e2e test covers only 404.
- [Tailwind v4 / Next 16 APIs may change between now and apply] → Versions are re-checked at install and recorded in tasks. The tasks pin exact versions in `package.json` via the lockfile.
- [`--experimental-https` needs mkcert permissions on Windows] → `dev` over HTTP remains available, and the README documents a one-time `mkcert -install`.

## Migration Plan

This is a greenfield addition, so no deploy or rollback applies. The only destructive step is replacing `brand/*.svg`. The previous files have been deleted and the repository is not under git, so this step is not reversible.

## Open Questions

- Final logo artwork and confirmation of the dark, error and warning colors. Answering them changes only token values and SVG files.