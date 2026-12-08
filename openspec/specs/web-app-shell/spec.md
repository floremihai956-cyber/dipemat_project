# web-app-shell Specification

## Purpose

Defines the branded frame of the Dipemat Segreteria web frontend: logos and favicon, public and portal layouts, the home page, the not-found and error pages, the centralised Italian texts and the mobile-first layout rule.

## Requirements

### Requirement: Brand assets
The frontend SHALL display the "Dipemat Segreteria" logos from the brand assets:
- the full logo on light backgrounds;
- the dark variant on dark backgrounds;
- the mark alone for the favicon.

Logo images SHALL have the accessible name "Dipemat Segreteria". "Dipemat Segreteria" SHALL be the only product name shown by the frontend.

#### Scenario: Logo follows the color scheme
- **WHEN** a page with the header is shown with `prefers-color-scheme: dark`
- **THEN** the dark logo variant is displayed from first paint and the light variant is not shown

#### Scenario: Favicon
- **WHEN** the browser requests the site icon
- **THEN** it receives an icon generated from the logo mark

#### Scenario: Single product name
- **WHEN** the page titles, logo names and footer of the built frontend are inspected
- **THEN** every product name they show is "Dipemat Segreteria"

### Requirement: Public layout
Public pages SHALL use a layout made of three parts: a header in the primary color showing the logo, centered content on the page background, and a footer with "© <year> Dipemat Segreteria", "Privacy" and "Assistenza".

#### Scenario: Public page structure
- **WHEN** the home page is rendered
- **THEN** it has one `header` landmark with the logo, one `main` landmark and one `footer` landmark

### Requirement: Portal layout
The frontend SHALL provide a portal layout for authenticated pages. It has a header with the logo, an area for the user's name and an "Esci" action, and a main content area. This layout SHALL NOT be treated as access control.

#### Scenario: Portal shell renders user slot
- **WHEN** a page using the portal layout is given a user display name
- **THEN** the header shows that name and an "Esci" control reachable by keyboard

### Requirement: Skip link
Each layout SHALL provide a "Vai al contenuto" skip link. It is the first focusable element and moves focus to the main content.

#### Scenario: Skip to content
- **WHEN** the user presses Tab once on a freshly loaded page and activates the link
- **THEN** focus moves to the `main` landmark

### Requirement: Home page
The page `/` SHALL show:
- the eyebrow "PER STUDI E SEGRETERIE";
- the title "La segreteria del tuo studio, in un unico posto";
- a short presentation;
- exactly two primary actions: "Sign up" linking to `/sign-up` and "Accedi" linking to `/accedi`;
- two feature highlights: "Agenda condivisa" and "Accesso protetto".

The page MUST NOT state that the number of users depends on the plan.

#### Scenario: Two actions
- **WHEN** an anonymous visitor opens `/`
- **THEN** a "Sign up" link to `/sign-up` and an "Accedi" link to `/accedi` are visible and reachable by keyboard

#### Scenario: No personal data requested
- **WHEN** `/` is rendered
- **THEN** it contains no form inputs

### Requirement: Not-found page
Any unknown path SHALL return HTTP 404. The page shows "Pagina non trovata", a short explanation and a "Torna alla home" link, and it uses the public layout.

#### Scenario: Unknown URL
- **WHEN** a visitor opens `/percorso-inesistente`
- **THEN** the response status is 404 and the page shows "Pagina non trovata" with a link to `/`

### Requirement: Generic error page
When a page fails to render because of an unexpected error, the frontend SHALL show "Qualcosa non ha funzionato" with a "Riprova" action that retries rendering, plus a "Torna alla home" link.

The page MUST NOT show stack traces, exception messages or other technical detail. It MAY show a support reference code only when the backend has provided one.

#### Scenario: Render error
- **WHEN** a page component throws during rendering
- **THEN** the generic error page is shown without technical details, and activating "Riprova" re-renders the segment

#### Scenario: Root layout failure
- **WHEN** the root layout itself throws
- **THEN** a minimal error page with the same Italian message is shown, still themed by tokens

### Requirement: Italian centralised texts
All user-visible interface texts SHALL be in Italian and defined in one central place, not written directly in components. The document language SHALL be `it`.

#### Scenario: Document language
- **WHEN** any page is loaded
- **THEN** the `html` element has `lang="it"`

#### Scenario: Text source
- **WHEN** a reviewer searches components for user-facing string literals
- **THEN** visible copy is read from the central text module

### Requirement: Mobile-first layout
Every page in this change SHALL be usable from a 360px-wide viewport without horizontal scrolling, and SHALL scale up to desktop widths of 1200px and more.

#### Scenario: No horizontal scroll at 360px
- **WHEN** `/`, the 404 page and the error page are rendered at 360×740
- **THEN** the document scroll width does not exceed the viewport width

### Requirement: Automated accessibility baseline
The pages in this change SHALL have no serious or critical automated accessibility violations in either theme.

#### Scenario: Axe scan
- **WHEN** the end-to-end smoke test scans `/` and the 404 page with axe, in light and dark themes
- **THEN** no violation with impact "serious" or "critical" is reported
