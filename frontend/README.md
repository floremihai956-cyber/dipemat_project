# Dipemat Segreteria — frontend

Interface and API calls only: no database, business logic or secrets here.

## Getting started

Requires Node.js 24.

```bash
npm install
cp .env.example .env.local
npx playwright install chromium   # once, for the end-to-end tests
npm run dev                       # http://localhost:3000
```

## Scripts

| Command                | What it does                                                                       |
| ---------------------- | ---------------------------------------------------------------------------------- |
| `npm run dev`          | Development server over HTTP                                                       |
| `npm run dev:https`    | Development server over HTTPS (see below)                                          |
| `npm run build`        | Production build                                                                   |
| `npm start`            | Serves the production build                                                        |
| `npm run lint`         | ESLint and the token-only color check                                              |
| `npm run typecheck`    | Route type generation and `tsc --noEmit` (strict)                                  |
| `npm test`             | Unit tests (Vitest, Testing Library), including contrast                           |
| `npm run e2e`          | Builds, serves on port 3100, runs Playwright and the bundle check                  |
| `npm run check:bundle` | Fails if the backend URL or a mock worker is in the browser bundle (needs a build) |
| `npm run format`       | Prettier (`npm run format:check` only verifies)                                    |

`/dev/ui` shows every component and the portal layout. It is a 404 in
production builds.

## Environment

All variables are described in [`.env.example`](.env.example).

`BACKEND_URL` makes the server forward `/api/*` to the backend. The browser only
ever calls same-origin `/api/...` paths.

**Next.js stores the rewrite at build time.** For production, set `BACKEND_URL`
when running `npm run build`; setting it only for `npm start` has no effect.
After changing it, build again. A server that starts without the variable logs a
warning.

## HTTPS development

The backend sets `Secure`, `__Host-` cookies, so use HTTPS when working on
sign-in flows:

```bash
npm run dev:https                 # https://localhost:3000
```

On the first run Next.js downloads [mkcert](https://github.com/FiloSottile/mkcert),
creates a certificate in `certificates/` (ignored by git) and installs a local
certificate authority in your trust store. On Windows, accept the security
prompt that appears; if it was dismissed, run the downloaded mkcert once with
`-install`. From then on your machine trusts certificates signed by that local
authority, so never share its private key. The hop from Next.js to the backend
can stay plain HTTP on localhost.

Only one development server can run per project folder.

## Colors and tokens

- Colors are defined **only** in `src/styles/tokens.css` (light and dark).
  `src/app/globals.css` maps them to Tailwind utilities such as
  `bg-accent-strong`; the stock Tailwind palette is disabled.
- `npm run lint` fails on color literals, named colors and stock palette classes
  anywhere else in `src/`. Logo SVG files are exempt.
- A new foreground/background combination must be added to
  `tests/unit/contrast.test.ts`.
- Never put white text on `primary` or `success`.
- **Da confermare** (not in the approved mockup): the whole dark theme, `danger`,
  `warning`, `warning-text`, and the derived `text-muted`, `border`,
  `border-input` and `success-text`.
- The logos in `public/brand/` and `src/app/icon.svg` are copies of `../brand/`.
  They are provisional and must be converted to paths before release.

## Texts

All interface texts are in `src/lib/texts/it.ts`. The only exception is the
developer-only `/dev/ui` page.

## Components (`src/components/ui`)

| Component       | Notes                                                                             |
| --------------- | --------------------------------------------------------------------------------- |
| `Button`        | primary, secondary, ghost; `href` renders a link; `sending` blocks double submits |
| `TextField`     | label, `hint`, `error` linked to the input                                        |
| `PasswordField` | show/hide toggle with `aria-pressed`                                              |
| `CodeField`     | one numeric one-time-code input, digits only, max 6                               |
| `Alert`         | info, success, warning, error; set `live` for messages shown after an action      |
| `Card`          | `default` and `section`                                                           |
| `Spinner`       | `role="status"` with an Italian name                                              |
| `Stepper`       | `current` is 1-based                                                              |
| `Badge`         | neutral, active, confirmed                                                        |
| `Icon`          | decorative inline SVG                                                             |

Layouts are in `src/components/layout`. Pages go in `src/app/(public)` or
`src/app/(portal)`. **The portal layout is not access control.**

## Notes for later changes

- Next.js 16.4 differs from older versions: read the guides in
  `node_modules/next/dist/docs/` (see `AGENTS.md`). Error boundaries receive
  `retry()`.
- `cacheComponents` (on in the default template) is deliberately not enabled: it
  keeps component state across navigations, which conflicts with clearing data
  on sign-out.
- Until `/sign-up` and `/accedi` exist, Next.js prefetch requests to them stay
  open, so end-to-end tests must not wait for `networkidle`.

## Versions and licences

Checked on 2026-12-01 (exact versions are locked in `package-lock.json`).

| Package                     | Version | Licence    |
| --------------------------- | ------- | ---------- |
| @axe-core/playwright        | 4.14.1  | MPL-2.0    |
| @playwright/test            | 1.65.1  | Apache-2.0 |
| @tailwindcss/postcss        | 4.3.5   | MIT        |
| @testing-library/dom        | 10.4.2  | MIT        |
| @testing-library/react      | 16.3.3  | MIT        |
| @testing-library/user-event | 14.6.13 | MIT        |
| @types/node                 | 24.19.4 | MIT        |
| @types/react                | 19.3.3  | MIT        |
| @types/react-dom            | 19.3.0  | MIT        |
| @vitejs/plugin-react        | 6.3.0   | MIT        |
| eslint                      | 9.39.5  | MIT        |
| eslint-config-next          | 16.4.6  | MIT        |
| jsdom                       | 29.1.1  | MIT        |
| next                        | 16.4.6  | MIT        |
| prettier                    | 3.10.1  | MIT        |
| prettier-plugin-tailwindcss | 0.8.1   | MIT        |
| react                       | 19.3.1  | MIT        |
| react-dom                   | 19.3.1  | MIT        |
| tailwindcss                 | 4.3.5   | MIT        |
| typescript                  | 5.9.3   | Apache-2.0 |
| vitest                      | 5.1.2   | MIT        |

All are MIT or Apache-2.0 except `@axe-core/playwright` (MPL-2.0), a test-only
tool that is not part of the application bundle. `eslint` 9 is reported as
unsupported by npm; it is the version the Next.js template installs.
