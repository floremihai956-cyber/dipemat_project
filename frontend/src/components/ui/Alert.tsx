import type { ReactNode } from "react";
import { texts } from "@/lib/texts/it";
import { cx } from "./cx";
import { Icon, type IconName } from "./Icon";

const TYPES = {
  info: { icon: "info", tone: "text-accent-strong", border: "border-primary" },
  success: {
    icon: "check",
    tone: "text-success-text",
    border: "border-success",
  },
  warning: {
    icon: "warning",
    tone: "text-warning-text",
    border: "border-warning",
  },
  error: { icon: "error", tone: "text-danger", border: "border-danger" },
} satisfies Record<string, { icon: IconName; tone: string; border: string }>;

export type AlertType = keyof typeof TYPES;

export function Alert({
  type = "info",
  live = false,
  children,
}: {
  type?: AlertType;
  /** Set for messages that appear after an action, so they are announced. */
  live?: boolean;
  children: ReactNode;
}) {
  const { icon, tone, border } = TYPES[type];
  const assertive = type === "error" || type === "warning";

  return (
    <div
      role={live ? (assertive ? "alert" : "status") : undefined}
      className={cx("flex gap-3 rounded-control border-2 bg-card p-3", border)}
    >
      <Icon name={icon} className={cx("size-5", tone)} />
      <div>
        <p className={cx("font-semibold", tone)}>
          {texts.components.alert[type]}
        </p>
        <div>{children}</div>
      </div>
    </div>
  );
}
