import type { Metadata } from "next";
import { PublicShell } from "@/components/layout/PublicShell";
import { Button } from "@/components/ui/Button";
import { texts } from "@/lib/texts/it";

export const metadata: Metadata = { title: texts.notFound.title };

export default function NotFound() {
  return (
    <PublicShell>
      <div className="flex flex-1 flex-col items-center justify-center gap-4 px-4 py-12 text-center">
        <p aria-hidden="true" className="text-6xl font-bold text-accent-strong">
          {texts.notFound.code}
        </p>
        <h1 className="text-2xl text-accent-strong">{texts.notFound.title}</h1>
        <p className="max-w-prose">{texts.notFound.text}</p>
        <Button href="/">{texts.notFound.home}</Button>
      </div>
    </PublicShell>
  );
}
