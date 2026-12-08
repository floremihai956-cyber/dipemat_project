import { texts } from "@/lib/texts/it";

// Plain <picture>: the browser picks the right variant before first paint,
// with no JavaScript. next/image adds nothing for a small local SVG.
export function Logo() {
  return (
    <picture>
      <source
        srcSet="/brand/logo-dark.svg"
        media="(prefers-color-scheme: dark)"
      />
      <img
        src="/brand/logo.svg"
        alt={texts.brand.name}
        width={174}
        height={48}
      />
    </picture>
  );
}
