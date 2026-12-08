import { Badge, Button, Card } from "@/components/ui";
import { texts } from "@/lib/texts/it";

const { home } = texts;

export default function Home() {
  return (
    <>
      <section className="px-4 py-10 lg:py-16">
        <div className="mx-auto grid w-full max-w-6xl items-center gap-10 lg:grid-cols-2">
          <div className="flex flex-col gap-5">
            <p className="text-[0.8125rem] font-semibold tracking-wider text-text-muted">
              {home.eyebrow}
            </p>
            <h1 className="text-3xl leading-tight text-accent-strong lg:text-5xl">
              {home.title}
            </h1>
            <p className="max-w-prose">{home.intro}</p>
            <div className="flex flex-wrap gap-3">
              <Button href="/sign-up">{home.signUp}</Button>
              <Button href="/accedi" variant="secondary">
                {home.signIn}
              </Button>
            </div>
          </div>

          {/* illustration with sample data: hidden from assistive technology */}
          <Card variant="section" aria-hidden="true">
            <p className="mb-3 font-semibold text-accent-strong">
              {home.agenda.title}
            </p>
            <ul className="flex flex-col gap-2">
              {home.agenda.items.map((item) => (
                <li
                  key={item.time}
                  className="flex items-center gap-3 rounded-control border border-border bg-card p-3"
                >
                  <span className="font-semibold tabular-nums">
                    {item.time}
                  </span>
                  {item.confirmed ? (
                    <Badge variant="confirmed">{home.agenda.confirmed}</Badge>
                  ) : (
                    <span>{item.label}</span>
                  )}
                </li>
              ))}
            </ul>
          </Card>
        </div>
      </section>

      <section
        aria-labelledby="features"
        className="flex-1 bg-surface px-4 py-10"
      >
        <div className="mx-auto w-full max-w-6xl">
          <h2 id="features" className="sr-only">
            {home.featuresTitle}
          </h2>
          <ul className="grid gap-4 md:grid-cols-2">
            {home.features.map((feature) => (
              <li key={feature.title}>
                <Card className="h-full">
                  <h3 className="mb-1 text-lg text-accent-strong">
                    {feature.title}
                  </h3>
                  <p>{feature.text}</p>
                </Card>
              </li>
            ))}
          </ul>
        </div>
      </section>
    </>
  );
}
