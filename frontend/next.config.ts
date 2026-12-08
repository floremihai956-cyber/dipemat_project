import type { NextConfig } from "next";

// Server-only on purpose (no NEXT_PUBLIC_ prefix): the browser always calls the
// same-origin /api path and never learns where the backend is.
// Next.js stores rewrites in the build output, so the value that counts for
// `next start` is the one present during `next build`.
const backendUrl = process.env.BACKEND_URL?.trim().replace(/\/+$/, "");

const nextConfig: NextConfig = {
  // Only the Docker image needs the standalone server; `next start` keeps working elsewhere.
  output: process.env.NEXT_OUTPUT === "standalone" ? "standalone" : undefined,
  async rewrites() {
    // the missing-variable warning is logged at startup by src/instrumentation.ts
    if (!backendUrl) return [];
    return [{ source: "/api/:path*", destination: `${backendUrl}/api/:path*` }];
  },
};

export default nextConfig;
