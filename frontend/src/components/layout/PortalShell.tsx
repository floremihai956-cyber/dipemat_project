import type { ReactNode } from "react";
import { PortalHeader, type PortalHeaderProps } from "./PortalHeader";
import { MAIN_ID, SkipLink } from "./SkipLink";

// A visual shell only. It is NOT access control: the backend enforces
// permissions, and page protection arrives with the login module.
export function PortalShell({
  children,
  ...header
}: PortalHeaderProps & { children: ReactNode }) {
  return (
    <>
      <SkipLink />
      <PortalHeader {...header} />
      <main id={MAIN_ID} tabIndex={-1} className="flex-1 bg-surface px-4 py-6">
        <div className="mx-auto w-full max-w-6xl">{children}</div>
      </main>
    </>
  );
}
