import type { ReactNode } from "react";
import { Footer } from "./Footer";
import { PublicHeader } from "./PublicHeader";
import { MAIN_ID, SkipLink } from "./SkipLink";

// Shared by the (public) route group, the 404 page and the error page.
export function PublicShell({ children }: { children: ReactNode }) {
  return (
    <>
      <SkipLink />
      <PublicHeader />
      <main id={MAIN_ID} tabIndex={-1} className="flex flex-1 flex-col">
        {children}
      </main>
      <Footer />
    </>
  );
}
