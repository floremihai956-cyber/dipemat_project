"use client";

import { ErrorContent } from "@/components/layout/ErrorContent";
import { texts } from "@/lib/texts/it";
import { inter } from "./fonts";
import "./globals.css";

// Replaces the root layout when that layout fails: kept minimal on purpose.
export default function GlobalError({ retry }: { retry: () => void }) {
  return (
    <html lang="it" className={inter.variable}>
      <body className="flex min-h-dvh flex-col antialiased">
        <title>{texts.genericError.title}</title>
        <main className="flex flex-1 flex-col">
          <ErrorContent onRetry={retry} />
        </main>
      </body>
    </html>
  );
}
