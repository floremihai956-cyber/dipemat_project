import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { describe, expect, test, vi } from "vitest";
import {
  Alert,
  Button,
  CodeField,
  PasswordField,
  Spinner,
  Stepper,
  TextField,
} from "@/components/ui";
import { Icon, iconNames } from "@/components/ui/Icon";

describe("Icon", () => {
  test.each(iconNames)("%s is decorative and has no color literal", (name) => {
    const { container } = render(<Icon name={name} />);
    const svg = container.querySelector("svg")!;
    expect(svg.getAttribute("aria-hidden")).toBe("true");
    expect(svg.getAttribute("stroke")).toBe("currentColor");
    expect(svg.outerHTML).not.toMatch(/#[0-9a-f]{3,8}|rgb\(|hsl\(/i);
  });
});

describe("Button", () => {
  function SubmitOnce({ onSend }: { onSend: () => void }) {
    const [sending, setSending] = useState(false);
    return (
      <Button
        sending={sending}
        onClick={() => {
          onSend();
          setSending(true);
        }}
      >
        Salva
      </Button>
    );
  }

  test("a double click sends only once", async () => {
    const onSend = vi.fn();
    render(<SubmitOnce onSend={onSend} />);
    await userEvent.dblClick(screen.getByRole("button"));
    expect(onSend).toHaveBeenCalledTimes(1);
    const button = screen.getByRole("button", { name: "Invio…" });
    expect(button.getAttribute("aria-busy")).toBe("true");
    expect((button as HTMLButtonElement).disabled).toBe(true);
  });

  test("ignores clicks while sending", async () => {
    const onClick = vi.fn();
    render(
      <Button sending onClick={onClick}>
        Salva
      </Button>,
    );
    await userEvent.dblClick(screen.getByRole("button"));
    expect(onClick).not.toHaveBeenCalled();
  });

  test("is activated by Enter and Space", async () => {
    const onClick = vi.fn();
    render(<Button onClick={onClick}>Salva</Button>);
    await userEvent.tab();
    await userEvent.keyboard("{Enter}");
    await userEvent.keyboard(" ");
    expect(onClick).toHaveBeenCalledTimes(2);
  });

  test("renders a link when given href", () => {
    render(<Button href="/accedi">Accedi</Button>);
    expect(screen.getByRole("link", { name: "Accedi" })).toHaveProperty(
      "pathname",
      "/accedi",
    );
  });
});

describe("TextField", () => {
  test("links the error and the hint to the input", () => {
    render(<TextField label="Email" hint="Aiuto" error="Email non valida." />);
    const input = screen.getByLabelText("Email");
    expect(input.getAttribute("aria-invalid")).toBe("true");
    const described = input
      .getAttribute("aria-describedby")!
      .split(" ")
      .map((id) => document.getElementById(id)?.textContent);
    expect(described).toEqual(["Aiuto", "Email non valida."]);
  });

  test("has no invalid state without an error", () => {
    render(<TextField label="Email" />);
    const input = screen.getByLabelText("Email");
    expect(input.hasAttribute("aria-invalid")).toBe(false);
    expect(input.hasAttribute("aria-describedby")).toBe(false);
  });

  test("clicking the label focuses the input", async () => {
    render(<TextField label="Email" />);
    await userEvent.click(screen.getByText("Email"));
    expect(document.activeElement).toBe(screen.getByRole("textbox"));
  });

  test("does not prevent pasting and passes attributes through", async () => {
    render(<TextField label="Email" autoComplete="email" inputMode="email" />);
    const input = screen.getByRole("textbox");
    // fireEvent returns false when a handler called preventDefault
    expect(fireEvent.paste(input)).toBe(true);
    await userEvent.click(input);
    await userEvent.paste("a@b.it");
    expect(input).toHaveProperty("value", "a@b.it");
    expect(input.getAttribute("autocomplete")).toBe("email");
    expect(input.getAttribute("inputmode")).toBe("email");
  });
});

describe("PasswordField", () => {
  test("toggles visibility and keeps focus on the toggle", async () => {
    render(<PasswordField label="Password" autoComplete="current-password" />);
    const input = screen.getByLabelText("Password", { selector: "input" });
    expect(input).toHaveProperty("type", "password");

    const toggle = screen.getByRole("button", { name: "Mostra password" });
    expect(toggle.getAttribute("aria-pressed")).toBe("false");
    await userEvent.click(toggle);

    expect(input).toHaveProperty("type", "text");
    expect(toggle.getAttribute("aria-pressed")).toBe("true");
    expect(toggle.getAttribute("aria-label")).toBe("Nascondi password");
    expect(document.activeElement).toBe(toggle);
    expect(fireEvent.paste(input)).toBe(true);
  });
});

describe("CodeField", () => {
  test("is a single numeric one-time-code input", () => {
    render(<CodeField label="Codice" />);
    const input = screen.getByRole("textbox");
    expect(input.getAttribute("inputmode")).toBe("numeric");
    expect(input.getAttribute("autocomplete")).toBe("one-time-code");
  });

  test.each([
    ["482913", "482913"],
    ["482 913", "482913"],
    ["48a2-9b13", "482913"],
    ["4829137", "482913"],
    ["abc", ""],
  ])("pasting %s gives %s", async (pasted, expected) => {
    const onChange = vi.fn();
    render(
      <CodeField label="Codice" onChange={(e) => onChange(e.target.value)} />,
    );
    const input = screen.getByRole("textbox");
    await userEvent.click(input);
    await userEvent.paste(pasted);
    expect(input).toHaveProperty("value", expected);
    if (expected) expect(onChange).toHaveBeenLastCalledWith(expected);
  });

  test("works as a controlled field and drops typed letters", async () => {
    function Controlled() {
      const [code, setCode] = useState("");
      return (
        <CodeField
          label="Codice"
          value={code}
          onChange={(e) => setCode(e.target.value)}
        />
      );
    }
    render(<Controlled />);
    await userEvent.type(screen.getByRole("textbox"), "1a2b3");
    expect(screen.getByRole("textbox")).toHaveProperty("value", "123");
  });
});

describe("Alert", () => {
  test.each([
    ["info", "status", "info", "Informazione"],
    ["success", "status", "check", "Conferma"],
    ["warning", "alert", "warning", "Avviso"],
    ["error", "alert", "error", "Errore"],
  ] as const)("%s: role %s, icon and text", (type, role, icon, title) => {
    const { container } = render(
      <Alert type={type} live>
        Messaggio
      </Alert>,
    );
    expect(screen.getByRole(role).textContent).toBe(`${title}Messaggio`);
    expect(container.querySelector(`[data-icon="${icon}"]`)).not.toBeNull();
  });

  test("a static alert is not a live region", () => {
    render(<Alert type="error">Messaggio</Alert>);
    expect(screen.queryByRole("alert")).toBeNull();
    expect(screen.queryByRole("status")).toBeNull();
  });
});

describe("Stepper and Spinner", () => {
  test("marks current and completed steps", () => {
    render(<Stepper steps={["Email", "Codice", "Dati"]} current={2} />);
    const [first, second, third] = screen.getAllByRole("listitem");
    expect(second!.getAttribute("aria-current")).toBe("step");
    expect(first!.hasAttribute("aria-current")).toBe(false);
    expect(first!.textContent).toContain("completato");
    expect(first!.querySelector('[data-icon="check"]')).not.toBeNull();
    expect(third!.textContent).not.toContain("completato");
  });

  test("the spinner has an Italian accessible name", () => {
    render(<Spinner />);
    expect(screen.getByRole("status", { name: "Caricamento" })).toBeDefined();
  });
});
