import { Button } from "@/components/ui/Button";
import { texts } from "@/lib/texts/it";

// Never receives the error object: no technical detail can reach the screen.
export function ErrorContent({ onRetry }: { onRetry: () => void }) {
  const { genericError } = texts;

  return (
    <div className="flex flex-1 flex-col items-center justify-center gap-4 px-4 py-12 text-center">
      <h1 className="text-2xl text-accent-strong">{genericError.title}</h1>
      <p className="max-w-prose">{genericError.text}</p>
      <div className="flex flex-wrap justify-center gap-3">
        <Button onClick={onRetry}>{genericError.retry}</Button>
        <Button href="/" variant="secondary">
          {genericError.home}
        </Button>
      </div>
    </div>
  );
}
