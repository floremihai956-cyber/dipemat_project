# Comandi per il deploy sull'hosting

Sequenza da copiare, in ordine. Spiegazioni e controlli in [`README.md`](README.md).
Server: `ubuntu@139.99.41.69`.
Dominio (provvisorio, su sslip.io): `test-dipemat-segreteria.139-99-41-69.sslip.io`; identità su `auth.test-dipemat-segreteria.139-99-41-69.sslip.io`.
Sostituire i segnaposto: `<dominio>` (il dominio qui sopra, senza `https://`), `<ip-admin>` (IP pubblico da cui si amministra), `<versione>` e `<commit>` (nome del pacchetto creato al passo 1).

**Dove si lanciano:** i blocchi `powershell` sul PC, in PowerShell; i blocchi `bash` sul server, dentro la sessione SSH.

Gli script `.sh` sul PC usano il bash di Git (non `bash` da solo, che è quello di WSL). In ogni nuova finestra di PowerShell, prima di tutto:

```powershell
cd C:\Progetti_lavoro\dipemat_project
$bash = "C:\Program Files\Git\bin\bash.exe"
```

---

## 0. DNS (pannello del dominio)

Con il dominio provvisorio su sslip.io **non serve alcun record**: il nome contiene già l'IP del server, basta la verifica qui sotto. I record A servono solo con un dominio vero (meglio deciderlo prima del primo avvio: entra nella configurazione di Zitadel).

```
<dominio>        A   139.99.41.69
auth.<dominio>   A   139.99.41.69
```

Verifica dal PC (devono rispondere con `139.99.41.69`):

```powershell
nslookup <dominio>
nslookup auth.<dominio>
```

## 1. Pacchetto (PC)

```powershell
git status                       # tutto committato?
& $bash deploy/package.sh        # -> deploy/dist/dipemat-<versione>-<commit>.tar.gz
scp deploy/dist/dipemat-<versione>-<commit>.tar.gz ubuntu@139.99.41.69:/tmp/
scp deploy/prepare-host.sh ubuntu@139.99.41.69:/tmp/
```

## 2. Preparazione del server (una volta sola)

Dal PC:

```powershell
ssh ubuntu@139.99.41.69
```

Sul server:

```bash
# SSH consentito solo dall'IP dell'amministratore (consigliato):
sudo SSH_ALLOW_FROM=<ip-admin> sh /tmp/prepare-host.sh #ip-admin echo $SSH_CLIENT
# oppure, lasciando SSH aperto a tutti:
# sudo sh /tmp/prepare-host.sh
```

## 3. Copia del progetto in /opt/dipemat

```bash
sudo tar -xzf /tmp/dipemat-<versione>-<commit>.tar.gz -C /opt
cd /opt/dipemat
ls                               # backend  deploy  docker  docker-compose.yml  frontend  scripts ...
```

## 4. `.env` e segreti di produzione (generati sul server, mai copiati dal PC)

```bash
cd /opt/dipemat
sudo cp deploy/env.production.example .env
sudo nano .env                   # controllare DOMAIN=test-dipemat-segreteria.139-99-41-69.sslip.io

sudo sh docker/secrets/generate-secrets.sh

# Mostra i segreti per salvarli SUBITO nel gestore di password (poi pulire lo schermo):
sudo sh -c 'for f in docker/secrets/*.txt; do echo "$f: $(cat "$f")"; done'
clear
```

## 5. Controlli preliminari

```bash
cd /opt/dipemat
sudo sh deploy/preflight.sh      # deve finire con "Controlli superati"
```

## 6. Deploy

```bash
cd /opt/dipemat
sudo sh deploy/deploy.sh         # primo avvio: alcuni minuti
sudo docker compose -f docker-compose.yml ps
```

In caso di errore:

```bash
sudo docker compose -f docker-compose.yml logs --tail 100 migrator zitadel zitadel-login api web proxy
```

## 7. Primo accesso e test di fumo

1. Aprire `https://auth.<dominio>/ui/console` e accedere come **`dipemat-admin`** con la password di `docker/secrets/admin_password.txt`. La 2FA viene richiesta al primo accesso.
2. In console configurare l'SMTP (senza, non partono le email di recupero password).
3. Sul server:

```bash
cd /opt/dipemat
sudo sh scripts/smoke-test.sh
```

Atteso: `Test di fumo superati su https://<dominio>.`

## 8. Porte aperte dall'esterno (dal PC, NON dal server)

Se SSH è limitato a `<ip-admin>`, lanciarlo da un'altra rete (es. hotspot del telefono):

```powershell
& $bash deploy/check-external-ports.sh <dominio>      # atteso: "OK: dall'esterno sono aperte solo 80 e 443."
```

## 9. Backup

```bash
cd /opt/dipemat
sudo docker compose -f docker-compose.yml --profile ops run --rm backup    # primo backup

# Backup giornaliero alle 02:30 (cron di root):
( sudo crontab -l 2>/dev/null; echo '30 2 * * * cd /opt/dipemat && docker compose -f docker-compose.yml --profile ops run --rm backup >> /var/log/dipemat-backup.log 2>&1' ) | sudo crontab -
sudo crontab -l
```

## 10. Misura delle risorse

```bash
sudo docker stats --no-stream --format '{{.Name}}\t{{.MemUsage}}\t{{.MemPerc}}\t{{.CPUPerc}}'
free -m
df -h /
sudo docker system df
```

---

## Aggiornamento a una nuova versione

Prima: aggiornare `APP_VERSION` in `deploy/env.production.example` e fare commit.

### Automatico, al push di `main` (dopo il primo deploy)

```powershell
# una volta sola:
& $bash deploy/setup-sync.sh ubuntu@139.99.41.69

# poi, a ogni aggiornamento:
git push

# push senza aggiornare il server:
$env:SKIP_DEPLOY = "1"; git push; Remove-Item Env:SKIP_DEPLOY
```

### A mano

PC:

```powershell
& $bash deploy/package.sh
scp deploy/dist/dipemat-<versione>-<commit>.tar.gz ubuntu@139.99.41.69:/tmp/
ssh ubuntu@139.99.41.69
```

Server:

```bash
sudo tar -xzf /tmp/dipemat-<versione>-<commit>.tar.gz -C /opt     # .env e docker/secrets/ restano intatti
# tar NON cancella i file tolti dal repository: rimuoverli a mano (oppure usare deploy/push-deploy.sh)
cd /opt/dipemat
sudo nano .env                                                     # APP_VERSION=<versione>
sudo sh deploy/deploy.sh                                           # fa prima il backup
sudo sh scripts/smoke-test.sh
```

Ritorno alla versione precedente: rimettere il vecchio `APP_VERSION` in `.env` e `sudo sh deploy/deploy.sh`.
