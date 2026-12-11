# Deploy di Dipemat Segreteria

Server Linux con Docker. I comandi da copiare, in ordine, sono in [`commands.md`](commands.md).

> **Stato attuale.** L'applicazione ha solo le fondamenta: il portale non è ancora collegato a Zitadel (moduli 1.1–1.4). Il deploy avvia già lo stack completo, ma non è un sistema da usare con dati reali.

## Contenuto

| File | Dove si lancia | A cosa serve |
|---|---|---|
| `prepare-host.sh` | server, una volta, come root | Docker, firewall (SSH, 80, 443), aggiornamenti di sicurezza |
| `env.production.example` | server | modello del `.env` (da completare: `DOMAIN`) |
| `preflight.sh` | server | controlli su `.env`, segreti, compose, porte, DNS, RAM, disco |
| `deploy.sh` | server | controlli, backup, build, avvio e attesa dello stack sano |
| `package.sh` | PC | pacchetto dal commit, senza segreti |
| `push-deploy.sh` | PC | pacchetto, copia sul server e `deploy.sh` in un comando |
| `setup-sync.sh` | PC, una volta | attiva il deploy automatico al push di `main` |
| `check-external-ports.sh` | PC | verifica che dall'esterno siano aperte solo 80 e 443 |

Fuori da questa cartella: `docker-compose.yml` (produzione), `docker/proxy/Caddyfile`, `docker/secrets/`, `backend/Dockerfile`, `frontend/Dockerfile`, `scripts/smoke-test.sh`, `.gitattributes`, `.githooks/pre-push`.

## Sincronizzazione al push

Il push di `main` aggiorna il server con lo stesso commit. Una volta per clone:

```bash
sh deploy/setup-sync.sh <utente>@<server>
```

- Senza `dipemat.deployServer` il push non fa deploy.
- `SKIP_DEPLOY=1 git push` salta il deploy.
- Se il deploy fallisce, il push viene annullato.
- Il primo deploy si fa a mano: il server deve già avere `.env` e segreti.
- `.gitattributes` mantiene LF nei file usati dal server, anche scritti da Windows.

## Prima di iniziare

- Server Ubuntu o Debian, **almeno 4 GB di RAM** (stima, da misurare) e 20 GB di disco, in UE.
- Due record DNS verso il server: `<dominio>` e `auth.<dominio>`. Il dominio va deciso prima: entra nella configurazione di Zitadel al primo avvio.
- Porte 80 e 443 raggiungibili (certificati Let's Encrypt), libere, oppure tenute dal proxy comune del server (sezione seguente).

## Dietro il proxy comune

Se sul server girano più progetti, le porte 80 e 443 le tiene un proxy comune a sé stante (progetto `edge`, in `/opt/edge`): gestisce HTTPS e certificati di tutti e inoltra ogni nome al Caddy del progetto giusto sulla rete Docker `edge`. I progetti non pubblicano porte su Internet.

Nel `.env` si tolgono i commenti al blocco "Proxy" (`SITE_SCHEME=http`, `TRUSTED_PROXIES=172.30.0.2/32`, `PROXY_HTTP_PUBLISH=127.0.0.1:8081`, `PROXY_HTTPS_PUBLISH=127.0.0.1:8444`, `EDGE_NETWORK=edge`, `EDGE_EXTERNAL=true`). Così:

- Caddy ascolta solo in HTTP. Edge lo raggiunge come `dipemat-proxy:80` sulla rete `edge`, mentre `127.0.0.1:8081` serve solo per le verifiche dal server;
- Caddy si fida degli header `X-Forwarded-*` solo da edge (`172.30.0.2`). Gli altri progetti non sono sulla rete di Dipemat e non possono falsificare l'IP del cliente;
- gli indirizzi pubblici restano `https://<dominio>` e `https://auth.<dominio>`, e il firewall resta aperto solo su 80 e 443.

La rete si crea una volta sola, prima di qualsiasi progetto: `docker network create --subnet 172.30.0.0/24 --ip-range 172.30.0.128/25 edge`. Il preflight controlla che esista.

Limite: edge vede in chiaro il traffico di tutti i progetti. Va bene se i progetti sullo stesso server hanno lo stesso titolare. Altrimenti serve un server per progetto (modalità diretta: blocco "Proxy" commentato).

## Dopo il primo deploy

1. Salvare fuori dal server i file di `docker/secrets/`.
2. Accedere a `https://auth.<dominio>/ui/console` come `dipemat-admin` (password in `admin_password.txt`). La 2FA viene richiesta al primo accesso.
3. In console configurare l'SMTP: senza, Zitadel non invia le email di recupero password.
4. `sh scripts/smoke-test.sh`.
5. Primo backup e cron giornaliero; copiarlo fuori dalla macchina.

Da fare con i moduli di autenticazione: creare in Zitadel il progetto e il client OIDC dell'applicazione (comando ripetibile del backend, con il token di `dipemat-bootstrap`).

## Regole di accesso

Il compose imposta alla **creazione dell'istanza**: registrazione autonoma disattivata, 2FA obbligatoria, password di almeno 12 caratteri (Zitadel chiede anche maiuscola, minuscola, cifra e simbolo), blocco dopo 5 tentativi. Il blocco di Zitadel **non scade da solo**: serve lo sblocco di un amministratore. Dopo il primo avvio queste regole si cambiano dalla console.

## Licenza

Il server Zitadel è AGPL-3.0, le pagine di login MIT. Usiamo le immagini ufficiali senza modifiche; se si modifica Zitadel, gli obblighi AGPL vanno valutati.

## Backup e ripristino

```bash
docker compose -f docker-compose.yml --profile ops run --rm backup
```

Contiene i database `dipemat` e `zitadel` e i token di Zitadel; non contiene `docker/secrets/`. Il servizio `restore` (stesso profilo, con `RESTORE_DIR` e `BACKUP_STAMP`) vale solo su un'installazione pulita. **Il ripristino non è ancora stato provato.**

## Cosa è stato verificato

Il 08/12/2026, in locale con `DOMAIN=localhost`: build delle due immagini, avvio di tutti i servizi, risposte attraverso il proxy, regole di accesso, backup. Non verificati: server reale, certificati pubblici, `deploy.sh`, `push-deploy.sh`, ripristino.
