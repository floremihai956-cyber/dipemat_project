// Runs once when the Next.js server starts (dev and production).
export function register() {
  if (!process.env.BACKEND_URL?.trim()) {
    console.warn(
      "[config] BACKEND_URL is not set. /api/* is forwarded only if it was set during the build.",
    );
  }
}
