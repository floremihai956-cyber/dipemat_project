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
- Porte 80 e 443 raggiungibili (certificati Let's Encrypt), libere oppure tenute da un altro proxy (sezione seguente).

## Dietro un altro proxy

Se sul server un altro progetto tiene già 80 e 443, Dipemat non le usa. Nel `.env` si tolgono i commenti al blocco "Proxy" (`SITE_SCHEME=http`, `TRUSTED_PROXIES=private_ranges`, `PROXY_HTTP_PUBLISH=127.0.0.1:81`, `PROXY_HTTPS_PUBLISH=127.0.0.1:444`). Così Caddy ascolta solo in HTTP su `127.0.0.1:81`, raggiungibile solo dal server stesso.

L'altro proxy gestisce HTTPS e certificati per `<dominio>` e `auth.<dominio>`, e inoltra le richieste a `http://127.0.0.1:81` mantenendo l'header `Host` originale e impostando `X-Forwarded-Proto: https`. Gli indirizzi pubblici restano `https://<dominio>` e `https://auth.<dominio>`, senza porta. Il firewall resta aperto solo su 80 e 443. Esempio per nginx installato sul server:

```nginx
server {
    listen 443 ssl;
    http2 on;
    server_name <dominio> auth.<dominio>;
    ssl_certificate     /etc/letsencrypt/live/<dominio>/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/<dominio>/privkey.pem;
    client_max_body_size 50m;

    location / {
        proxy_pass http://127.0.0.1:81;
        proxy_http_version 1.1;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto https;
    }
}
```

Certificato: `sudo certbot --nginx -d <dominio> -d auth.<dominio>`.

Se l'altro proxy gira in un container Docker, non raggiunge `127.0.0.1` del server. In quel caso la porta va pubblicata sull'IP del gateway della sua rete (`docker network inspect <rete> -f '{{(index .IPAM.Config 0).Gateway}}'`, per esempio `PROXY_HTTP_PUBLISH=172.18.0.1:81`). Se l'altro proxy è un Caddy, basta aggiungere al suo Caddyfile:

```caddyfile
<dominio>, auth.<dominio> {
	reverse_proxy 172.18.0.1:81
}
```

Caddy mantiene l'header `Host`, imposta `X-Forwarded-Proto` e prende da solo i certificati dei due nomi.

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
