"use client";

import { useId, type ComponentProps, type ReactNode } from "react";
import { cx } from "./cx";
import { Icon } from "./Icon";

export type TextFieldProps = ComponentProps<"input"> & {
  label: string;
  hint?: string;
  error?: string;
  /** Control rendered inside the field row, after the input. */
  trailing?: ReactNode;
};

export function TextField({
  label,
  hint,
  error,
  trailing,
  id,
  className,
  "aria-describedby": describedBy,
  ...inputProps
}: TextFieldProps) {
  const generatedId = useId();
  const inputId = id ?? generatedId;
  const hintId = `${inputId}-hint`;
  const errorId = `${inputId}-error`;

  return (
    <div className="flex flex-col gap-1">
      <label htmlFor={inputId} className="font-semibold">
        {label}
      </label>
      <div className="flex items-stretch gap-2">
        <input
          {...inputProps}
          id={inputId}
          aria-invalid={error ? true : undefined}
          aria-describedby={
            cx(describedBy, hint && hintId, error && errorId) || undefined
          }
          className={cx(
            "min-h-11 w-full min-w-0 rounded-control border bg-card px-3 py-2 text-base text-text",
            error ? "border-danger" : "border-border-input",
            className,
          )}
        />
        {trailing}
      </div>
      {hint && (
        <p id={hintId} className="text-[0.8125rem] text-text-muted">
          {hint}
        </p>
      )}
      {error && (
        <p
          id={errorId}
          className="flex items-start gap-1 text-[0.8125rem] text-danger"
        >
          <Icon name="error" className="size-4" />
          <span>{error}</span>
        </p>
      )}
    </div>
  );
}
