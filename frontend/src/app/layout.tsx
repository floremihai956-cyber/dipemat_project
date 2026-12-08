import type { Metadata } from "next";
import { texts } from "@/lib/texts/it";
import { inter } from "./fonts";
import "./globals.css";

export const metadata: Metadata = {
  title: { default: texts.brand.name, template: `%s · ${texts.brand.name}` },
  description: texts.meta.description,
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    // Browser extensions (e.g. Scribe) add attributes to <html> before React
    // loads. This silences only attribute differences on this element, not on
    // its children.
    <html lang="it" className={inter.variable} suppressHydrationWarning>
      <body className="flex min-h-dvh flex-col antialiased">{children}</body>
    </html>
  );
}
