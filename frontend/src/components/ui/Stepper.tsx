import { texts } from "@/lib/texts/it";
import { cx } from "./cx";
import { Icon } from "./Icon";

export function Stepper({
  steps,
  current,
}: {
  steps: readonly string[];
  /** 1-based index of the current step */
  current: number;
}) {
  return (
    <ol aria-label={texts.components.stepper} className="flex flex-wrap gap-4">
      {steps.map((step, index) => {
        const number = index + 1;
        const done = number < current;
        const active = number === current;
        return (
          <li
            key={step}
            aria-current={active ? "step" : undefined}
            className={cx(
              "flex items-center gap-2",
              active ? "font-bold" : "text-text-muted",
            )}
          >
            <span
              className={cx(
                "flex size-7 items-center justify-center rounded-full border-2",
                done && "border-success bg-success text-on-success",
                active &&
                  "border-accent-strong bg-accent-strong text-on-accent",
                !done && !active && "border-border-input",
              )}
            >
              {done ? <Icon name="check" className="size-4" /> : number}
            </span>
            <span>{step}</span>
            {done && (
              <span className="sr-only">{texts.components.stepCompleted}</span>
            )}
          </li>
        );
      })}
    </ol>
  );
}
