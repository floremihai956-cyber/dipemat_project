import type { ReactNode } from "react";
import { cx } from "./cx";
import { Icon } from "./Icon";

const VARIANTS = {
  neutral: "border-border-input bg-card text-text",
  active: "border-primary bg-primary text-on-primary",
  confirmed: "border-success bg-success text-on-success",
};

export function Badge({
  variant = "neutral",
  children,
}: {
  variant?: keyof typeof VARIANTS;
  children: ReactNode;
}) {
  return (
    <span
      className={cx(
        "inline-flex items-center gap-1 rounded-full border px-3 py-0.5 text-[0.8125rem] font-semibold",
        VARIANTS[variant],
      )}
    >
      {variant === "confirmed" && <Icon name="check" className="size-3.5" />}
      {children}
    </span>
  );
}
