# Comandi per il deploy

Sostituire `<dominio>`, `<utente>`, `<server>`, `<ip-admin>`, `<pacchetto>`.

## 1. Pacchetto (PC, Git Bash, radice del progetto)

```bash
git status                       # tutto committato?
sh deploy/package.sh             # -> deploy/dist/<pacchetto>
scp deploy/dist/<pacchetto> deploy/prepare-host.sh <utente>@<server>:/tmp/
```

## 2. Server, una volta sola

```bash
ssh <utente>@<server>
sudo SSH_ALLOW_FROM=<ip-admin> sh /tmp/prepare-host.sh
sudo tar -xzf /tmp/<pacchetto> -C /opt
cd /opt/dipemat
sudo cp deploy/env.production.example .env
sudo nano .env                   # DOMAIN=<dominio>
sudo sh docker/secrets/generate-secrets.sh     # salvare subito una copia fuori dal server
```

## 3. Deploy

```bash
cd /opt/dipemat
sudo sh deploy/deploy.sh         # esegue anche preflight.sh
sudo sh scripts/smoke-test.sh
```

In caso di errore:

```bash
sudo docker compose -f docker-compose.yml logs --tail 100 migrator zitadel zitadel-login api web proxy
```

## 4. Porte e backup

```bash
sh deploy/check-external-ports.sh <dominio>    # dal PC, non dal server

# sul server: backup giornaliero alle 02:30
( sudo crontab -l 2>/dev/null; echo '30 2 * * * cd /opt/dipemat && docker compose -f docker-compose.yml --profile ops run --rm backup >> /var/log/dipemat-backup.log 2>&1' ) | sudo crontab -
```

## 5. Aggiornamenti (PC)

Aggiornare `APP_VERSION` in `deploy/env.production.example`, fare commit, poi:

```bash
git push                         # su main: aggiorna anche il server
```
