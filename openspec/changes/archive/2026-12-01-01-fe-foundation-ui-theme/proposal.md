# Proposal

## Why

Every phase 1 frontend module (sign up, payment result, master registration, login/2FA, dashboard) depends on a shared Next.js project, a theme and a set of accessible base components. When this change was proposed none of that existed: there was no `frontend/` directory, and the assets in `brand/` did not match the "Dipemat Segreteria" mockup (`Dipemat_Segreteria_Mockup_fase1.pdf`, pages 2–6). This change builds the foundation (frontend module 1.0) once, so the later modules only add pages.

## What Changes

- New Next.js project in `frontend/`: latest stable version (16.x at the time of writing), App Router, TypeScript strict, ESLint, Prettier, and the scripts `lint`, `typecheck`, `test`, `build` and `e2e` (Vitest + Testing Library, Playwright).
- A theme built from design tokens with the Dipemat Segreteria palette, exposed as CSS variables and Tailwind v4 theme values. It has a light theme and a dark theme that follows `prefers-color-scheme`. Tailwind's default color palette is disabled, so no color outside the tokens can be used. Inter is loaded with `next/font` and falls back to `system-ui`.
- Base components in `components/ui`: Button (primary, secondary and ghost variants, plus a loading/disabled state), TextField, PasswordField (show/hide with `aria-pressed`), CodeField (one numeric `one-time-code` input), Alert (info, success, warning and error, always with text and an icon), Card (two surface variants), Spinner, Stepper and Badge.
- A public layout (header with the logo and centered content) and a portal layout (header with the logo, a user slot and "Esci", and a content area). The portal layout is only a shell; route protection arrives in a later change.
- A home page `/` with a short presentation and two actions: "Sign up" → `/sign-up` and "Accedi" → `/accedi`. It also has an Italian 404 page (`not-found`) and a generic error page (`error` / `global-error`) with "Riprova" and "Torna alla home". Neither page shows technical details.
- All Italian UI texts live in one module.
- Branding: provisional "Dipemat Segreteria" SVG logos (`logo.svg`, `logo-dark.svg`, `logo-mark.svg`) replace the previous ones in `brand/`. The previous files are not kept (decided on 2026-12-01). The favicon comes from the mark. The logo changes with the color scheme and does not flash.
- `/api/*` is rewritten to the backend through a server-only environment variable (`BACKEND_URL`), with `.env.example` documenting it. Local development runs over HTTPS (`next dev --experimental-https`) so that `Secure`/`__Host-` cookies work.
- **Out of scope** (each belongs to a later change):
  - API client, CSRF and error mapping (`02-fe-api-client-errors`)
  - `destinationFor(me)` redirects on `/` (02/07)
  - real pages behind `/sign-up` and `/accedi` (03/07)
  - CSP and security headers, no-cache rules on auth pages (`15-fe-release-hardening`)
  - final vector logo (converted to paths) and confirmation of the proposed error, warning and dark colors

## Capabilities

### New Capabilities
- `web-design-system`: design tokens (light and dark), typography, a token-only color rule, contrast guarantees, and the behavior and accessibility contract of the base UI components.
- `web-app-shell`: branding assets and favicon, the public and portal layouts, the home page, the 404 and generic error pages, the central Italian texts, and the 360px mobile-first layout rule.
- `web-dev-platform`: frontend project scripts and quality gates, the `/api` rewrite to the backend from configuration, the environment example, and local HTTPS development.

### Modified Capabilities
- None. `openspec/specs/` is empty.

## Impact

- **New code**: `frontend/` (whole project), `frontend/public/brand/`, `frontend/src/app/icon.svg`.
- **Brand assets**: `brand/logo.svg`, `brand/logo-dark.svg` and `brand/logo-mark.svg` are replaced with provisional Dipemat Segreteria versions.
- **Documentation**: on 2026-12-01 ANALISI.md (name and §13) and `PROMPT_FRONTEND_NEXTJS.md` were aligned with the approved mockup.
- **Dependencies**: next, react, react-dom, tailwindcss v4, @tailwindcss/postcss, typescript, eslint and eslint-config-next, prettier, vitest, @testing-library/react, jsdom, @playwright/test and @axe-core/playwright. All of them are MIT or Apache-2.0 except @axe-core/playwright (MPL-2.0, test-only, not shipped); licenses were checked at install time.
- **Backend**: no API calls yet. The `/api` rewrite only needs the backend from `01-foundation-db-tenants` to be reachable for the "Avvio e health" joint check.
