"use client";

import type { ChangeEvent } from "react";
import { cx } from "./cx";
import { TextField, type TextFieldProps } from "./TextField";

const LENGTH = 6;

export function sanitizeCode(value: string) {
  return value.replace(/\D/g, "").slice(0, LENGTH);
}

type CodeFieldProps = Omit<
  TextFieldProps,
  "type" | "trailing" | "inputMode" | "autoComplete" | "maxLength"
>;

// No maxLength attribute on purpose: the browser would truncate a pasted
// "482 913" before the space is removed. The limit is applied here.
export function CodeField({ onChange, className, ...props }: CodeFieldProps) {
  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    const clean = sanitizeCode(event.target.value);
    if (clean !== event.target.value) event.target.value = clean;
    onChange?.(event);
  }

  return (
    <TextField
      {...props}
      type="text"
      inputMode="numeric"
      autoComplete="one-time-code"
      onChange={handleChange}
      className={cx("tracking-[0.4em] tabular-nums", className)}
    />
  );
}
