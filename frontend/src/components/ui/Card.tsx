import type { ComponentProps } from "react";
import { cx } from "./cx";

const VARIANTS = {
  /** white card, for light-blue pages */
  default: "bg-card",
  /** light-blue card, for white pages */
  section: "bg-surface",
};

export function Card({
  variant = "default",
  className,
  ...props
}: ComponentProps<"div"> & { variant?: keyof typeof VARIANTS }) {
  return (
    <div
      {...props}
      className={cx(
        "rounded-card border border-border p-5",
        VARIANTS[variant],
        className,
      )}
    />
  );
}
