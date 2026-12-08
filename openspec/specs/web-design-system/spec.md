# web-design-system Specification

## Purpose

Defines the visual tokens, theming and accessible base UI components of the Dipemat Segreteria web frontend, so every page looks consistent and meets WCAG AA in both light and dark themes.

## Requirements

### Requirement: Palette tokens
The frontend SHALL define its colors only as named design tokens. Light theme values: background `#FFFFFF`, surface `#E8F4FA`, primary `#5BB8E0`, accent-strong `#1E5A8A`, text `#2E3A45`, success `#4CC9A0`, danger `#C2413A`, warning `#B7791F`. Further tokens (muted text, borders, on-color text, dark values) MAY be derived and are documented next to the palette.

#### Scenario: Token values match the approved palette
- **WHEN** the light theme token set is inspected
- **THEN** background, surface, primary, accent-strong, text and success equal the mockup values listed above

#### Scenario: Proposed colors are marked provisional
- **WHEN** the token documentation is read
- **THEN** danger, warning and every dark-theme value are labelled "da confermare"

### Requirement: Token-only colors
Application code SHALL NOT use colors that are not design tokens. Logo SVG files are exempt.

#### Scenario: Literal color in a component is rejected
- **WHEN** a component or stylesheet outside the token definition contains a hex, `rgb()`, `hsl()` or named color literal
- **THEN** the color check fails the `lint` script

#### Scenario: Default framework palette unavailable
- **WHEN** a developer uses a utility class from the CSS framework's default palette (for example a stock gray or red)
- **THEN** no color is generated for it and the token check reports it

### Requirement: System color scheme
The frontend SHALL show the dark theme when the operating system prefers a dark color scheme and the light theme otherwise. No manual switch is required. The page MUST NOT flash the wrong theme on load.

#### Scenario: Dark preference
- **WHEN** the page is loaded with `prefers-color-scheme: dark`
- **THEN** background, surfaces, text and buttons use the dark token values from the first paint

#### Scenario: Preference changes at runtime
- **WHEN** the system preference switches from light to dark while a page is open
- **THEN** the page switches to the dark theme without a reload

### Requirement: Text contrast
Every pairing of text color and background used by the design system SHALL reach a contrast ratio of at least 4.5:1, in both themes. The only exception is bold text of 18.66px or more, which SHALL reach at least 3:1. White on primary (celeste) and white on success (menta) MUST NOT be used for text.

#### Scenario: Automated contrast check
- **WHEN** the unit tests run
- **THEN** a test computes the WCAG ratio for each declared foreground/background token pair in both themes and fails if any pair is below its threshold

#### Scenario: Warning text
- **WHEN** a warning message is displayed
- **THEN** its text uses a token pair that passes 4.5:1, even if the warning hue itself does not

### Requirement: Status not by color alone
Components that convey state (alert type, badge, field error, step status) SHALL convey it with text or an icon as well as color.

#### Scenario: Error alert in grayscale
- **WHEN** an error Alert is rendered
- **THEN** it shows an icon and text that identify it as an error, without relying on color

### Requirement: Typography
The frontend SHALL use the Inter font, served by the application itself, with `system-ui` as a fallback. It MUST NOT load fonts from third-party origins at runtime. Body text is 15–16px with line height 1.5; help text is 12–13px; titles use weight 700 and subtitles weight 600.

#### Scenario: No external font request
- **WHEN** any page is loaded
- **THEN** no network request is sent to a third-party font host

### Requirement: Visible focus
Every interactive component SHALL show a visible focus indicator when focused from the keyboard. The indicator is a 3px ring in the primary color around a border in the accent-strong color (or the dark-theme equivalents).

#### Scenario: Keyboard focus on a button
- **WHEN** the user tabs to a Button
- **THEN** a 3px focus ring is visible around it

### Requirement: Button component
The design system SHALL provide a Button with primary, secondary and ghost variants and a disabled state. A Button in the sending state SHALL be disabled, show a spinner and an accessible busy label, and ignore further activations.

#### Scenario: Double activation while sending
- **WHEN** a Button in the sending state is clicked twice
- **THEN** its action handler is not invoked again and the button exposes `aria-busy="true"`

#### Scenario: Primary contrast
- **WHEN** a primary Button is rendered in the light theme
- **THEN** its label is white on accent-strong (7.2:1 or more)

### Requirement: Text field component
The design system SHALL provide a TextField with a visible label linked to the input. It SHALL support optional help text and an error message. The error message is announced and linked through `aria-describedby`, and the input is marked `aria-invalid` while in error. The field SHALL accept `autocomplete` and `inputmode` attributes and MUST NOT block pasting.

#### Scenario: Field in error
- **WHEN** a TextField receives an error message
- **THEN** the input has `aria-invalid="true"` and its `aria-describedby` includes the id of the visible error text

#### Scenario: Label activation
- **WHEN** the user clicks the label
- **THEN** the input receives focus

### Requirement: Password field component
The design system SHALL provide a PasswordField with a show/hide toggle button. The toggle exposes its state with `aria-pressed` and has an Italian accessible name. Pasting SHALL always be allowed, and the field SHALL accept `current-password` or `new-password` autocomplete.

#### Scenario: Reveal password
- **WHEN** the user activates the toggle
- **THEN** the value becomes visible, the toggle has `aria-pressed="true"` and focus stays on the toggle

### Requirement: Code field component
The design system SHALL provide a CodeField for 6-digit codes. It is a single input with `inputmode="numeric"`, `autocomplete="one-time-code"` and a maximum of 6 characters, and it allows pasting.

#### Scenario: Paste a code
- **WHEN** the user pastes "482913" into the CodeField
- **THEN** the whole code is accepted in the single input

#### Scenario: Paste with spaces
- **WHEN** the user pastes "482 913"
- **THEN** the value becomes "482913"

### Requirement: Alert component
The design system SHALL provide an Alert with info, success, warning and error types. Each type shows an icon and text. An Alert used for a dynamic message SHALL be announced through a live region: polite for info and success, assertive for error.

#### Scenario: Dynamic error announced
- **WHEN** an error Alert is inserted after a failed action
- **THEN** screen readers announce its text without moving focus

### Requirement: Card, Spinner, Stepper and Badge components
The design system SHALL provide the following, all keyboard-neutral and themed:
- a Card in two variants: a white card on a light-blue page, and a section card in light blue on a white page, with 14px corners and a thin border;
- a Spinner with an accessible label;
- a Stepper that marks the current step with `aria-current="step"` and shows completed steps with text or an icon;
- a Badge with neutral, active and confirmed (menta) variants.

#### Scenario: Stepper current step
- **WHEN** a Stepper is rendered on step 2 of 3
- **THEN** step 2 has `aria-current="step"` and step 1 is identified as completed by text or an icon

#### Scenario: Spinner accessible name
- **WHEN** a Spinner is rendered
- **THEN** it exposes `role="status"` with an Italian label such as "Caricamento"
