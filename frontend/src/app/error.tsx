"use client";

import { ErrorContent } from "@/components/layout/ErrorContent";
import { PublicShell } from "@/components/layout/PublicShell";

// retry() fetches and renders the segment again (Next.js 16.3+).
export default function ErrorPage({ retry }: { retry: () => void }) {
  return (
    <PublicShell>
      <ErrorContent onRetry={retry} />
    </PublicShell>
  );
}
