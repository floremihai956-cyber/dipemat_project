import { texts } from "@/lib/texts/it";

// "Privacy" and "Assistenza" have no destination yet, so they are not links.
export function Footer() {
  return (
    <footer className="border-t border-border px-4 py-4 text-center text-[0.8125rem] text-text-muted">
      <p>
        {texts.layout.copyright(new Date().getFullYear())}
        {" · "}
        {texts.layout.privacy}
        {" · "}
        {texts.layout.support}
      </p>
    </footer>
  );
}
