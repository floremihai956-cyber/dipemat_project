// Every user-visible text of the interface lives here (Italian only).
export const texts = {
  brand: {
    name: "Dipemat Segreteria",
  },
  meta: {
    description: "La segreteria del tuo studio, in un unico posto.",
  },
  layout: {
    skipLink: "Vai al contenuto",
    privacy: "Privacy",
    support: "Assistenza",
    signOut: "Esci",
    copyright: (year: number) => `© ${year} Dipemat Segreteria`,
  },
  components: {
    spinner: "Caricamento",
    sending: "Invio…",
    showPassword: "Mostra password",
    hidePassword: "Nascondi password",
    stepCompleted: "completato",
    stepper: "Avanzamento",
    alert: {
      info: "Informazione",
      success: "Conferma",
      warning: "Avviso",
      error: "Errore",
    },
  },
  home: {
    eyebrow: "PER STUDI E SEGRETERIE",
    title: "La segreteria del tuo studio, in un unico posto",
    intro:
      "Agenda, pazienti e promemoria per il tuo team. Scegli un piano, crea l'account dell'amministratore e inizia in pochi minuti.",
    signUp: "Sign up",
    signIn: "Accedi",
    agenda: {
      title: "Oggi",
      confirmed: "Appuntamento fissato",
      items: [
        { time: "09:00", label: "Prima visita", confirmed: false },
        { time: "10:30", label: "Appuntamento fissato", confirmed: true },
        { time: "12:00", label: "Controllo", confirmed: false },
      ],
    },
    featuresTitle: "Cosa offre",
    features: [
      {
        title: "Agenda condivisa",
        text: "Tutto il team vede gli stessi appuntamenti.",
      },
      {
        title: "Accesso protetto",
        text: "Verifica in due passaggi per ogni utente.",
      },
    ],
  },
  notFound: {
    title: "Pagina non trovata",
    text: "L'indirizzo potrebbe essere sbagliato o la pagina non esiste più.",
    code: "404",
    home: "Torna alla home",
  },
  genericError: {
    title: "Qualcosa non ha funzionato",
    text: "Si è verificato un errore imprevisto. Riprova tra qualche istante.",
    retry: "Riprova",
    home: "Torna alla home",
  },
} as const;
