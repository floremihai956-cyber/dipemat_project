import { notFound } from "next/navigation";
import { Showcase } from "./Showcase";

// Development only: a 404 in production builds.
export default function DevUiPage() {
  if (process.env.NODE_ENV === "production") notFound();
  return <Showcase />;
}
