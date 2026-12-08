import { texts } from "@/lib/texts/it";
import { Icon } from "./Icon";

export function Spinner({
  label = texts.components.spinner,
}: {
  label?: string;
}) {
  return (
    <span role="status" aria-label={label} className="inline-flex">
      <Icon name="spinner" className="size-6 animate-spin text-accent-strong" />
      <span className="sr-only">{label}</span>
    </span>
  );
}
