"use client";

import { Button } from "@/components/ui/Button";
import { texts } from "@/lib/texts/it";
import { Logo } from "./Logo";

export type PortalHeaderProps = {
  userName?: string;
  onSignOut?: () => void;
};

export function PortalHeader({ userName, onSignOut }: PortalHeaderProps) {
  return (
    <header className="bg-header-bg px-4 text-header-text">
      <div className="mx-auto flex w-full max-w-6xl flex-wrap items-center justify-between gap-3 py-3">
        <Logo />
        <div className="flex min-w-0 items-center gap-3">
          {userName && <span className="min-w-0 break-words">{userName}</span>}
          <Button variant="secondary" onClick={onSignOut}>
            {texts.layout.signOut}
          </Button>
        </div>
      </div>
    </header>
  );
}
