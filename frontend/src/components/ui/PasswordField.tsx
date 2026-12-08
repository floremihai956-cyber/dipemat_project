"use client";

import { useState } from "react";
import { texts } from "@/lib/texts/it";
import { Icon } from "./Icon";
import { TextField, type TextFieldProps } from "./TextField";

type PasswordFieldProps = Omit<
  TextFieldProps,
  "type" | "trailing" | "autoComplete"
> & {
  autoComplete: "current-password" | "new-password";
};

export function PasswordField(props: PasswordFieldProps) {
  const [visible, setVisible] = useState(false);

  return (
    <TextField
      {...props}
      type={visible ? "text" : "password"}
      autoCapitalize="none"
      spellCheck={false}
      trailing={
        <button
          type="button"
          aria-pressed={visible}
          aria-label={
            visible
              ? texts.components.hidePassword
              : texts.components.showPassword
          }
          onClick={() => setVisible((value) => !value)}
          className="flex min-w-11 cursor-pointer items-center justify-center rounded-control border border-border-input bg-card text-accent-strong"
        >
          <Icon name={visible ? "eye-off" : "eye"} />
        </button>
      }
    />
  );
}
