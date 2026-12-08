"use client";

import Link from "next/link";
import type { ComponentProps, ReactNode } from "react";
import { texts } from "@/lib/texts/it";
import { cx } from "./cx";
import { Icon } from "./Icon";

const BASE =
  "inline-flex min-h-11 items-center justify-center gap-2 rounded-control border-2 px-5 py-2 font-semibold hover:underline";

const VARIANTS = {
  primary: "border-accent-strong bg-accent-strong text-on-accent",
  secondary: "border-accent-strong bg-card text-accent-strong",
  ghost: "border-transparent text-accent-strong",
};

type CommonProps = {
  variant?: keyof typeof VARIANTS;
  className?: string;
  children: ReactNode;
};

type LinkProps = CommonProps & { href: string };

type NativeProps = CommonProps &
  Omit<ComponentProps<"button">, keyof CommonProps> & {
    href?: undefined;
    /** Disables the button and shows progress: protects from double submits. */
    sending?: boolean;
  };

export function Button(props: LinkProps | NativeProps) {
  if (props.href !== undefined) {
    const { href, variant = "primary", className, children } = props;
    return (
      <Link href={href} className={cx(BASE, VARIANTS[variant], className)}>
        {children}
      </Link>
    );
  }

  const {
    variant = "primary",
    className,
    children,
    sending = false,
    disabled,
    type = "button",
    ...rest
  } = props;

  return (
    <button
      {...rest}
      type={type}
      disabled={disabled || sending}
      aria-busy={sending || undefined}
      className={cx(
        BASE,
        VARIANTS[variant],
        "cursor-pointer disabled:cursor-not-allowed disabled:no-underline disabled:opacity-60",
        className,
      )}
    >
      {sending ? (
        <>
          <Icon name="spinner" className="size-5 animate-spin" />
          {texts.components.sending}
        </>
      ) : (
        children
      )}
    </button>
  );
}
