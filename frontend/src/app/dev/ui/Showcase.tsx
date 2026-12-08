"use client";

import { PortalShell } from "@/components/layout/PortalShell";
import {
  Alert,
  Badge,
  Button,
  Card,
  CodeField,
  PasswordField,
  Spinner,
  Stepper,
  TextField,
} from "@/components/ui";

// Developer-only samples: these strings are not part of the product interface,
// so they are not in the texts module.
export function Showcase() {
  return (
    <PortalShell userName="Mario Rossi">
      <div className="flex flex-col gap-4">
        <h1 className="text-2xl text-accent-strong">Componenti base</h1>
        <Card className="flex flex-wrap gap-3">
          <Button>Primario</Button>
          <Button variant="secondary">Secondario</Button>
          <Button variant="ghost">Ghost</Button>
          <Button disabled>Disabilitato</Button>
          <Button sending>Invia</Button>
        </Card>
        <Card className="flex flex-col gap-3">
          <TextField label="Nome" hint="Testo di aiuto" />
          <TextField
            label="Email"
            error="Inserisci un'email valida."
            defaultValue="mario@"
          />
          <PasswordField label="Password" autoComplete="new-password" />
          <CodeField label="Codice a 6 cifre" />
        </Card>
        <Card className="flex flex-col gap-3">
          <Alert type="info">Messaggio neutro.</Alert>
          <Alert type="success">Operazione riuscita.</Alert>
          <Alert type="warning">Riprova tra 60 secondi.</Alert>
          <Alert type="error">Qualcosa non ha funzionato.</Alert>
        </Card>
        <Card className="flex flex-col gap-3">
          <Stepper steps={["Email", "Codice", "Dati"]} current={2} />
          <Spinner />
          <div className="flex flex-wrap gap-2">
            <Badge>Neutro</Badge>
            <Badge variant="active">Attivo</Badge>
            <Badge variant="confirmed">Appuntamento fissato</Badge>
          </div>
        </Card>
        <Card variant="section">Card di sezione</Card>
      </div>
    </PortalShell>
  );
}
