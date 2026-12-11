#!/bin/sh
# Primo deploy e aggiornamenti. Sul server, dalla radice del progetto (/opt/dipemat):
#
#   sh deploy/deploy.sh
#
# 1. esegue i controlli di deploy/preflight.sh (si ferma se falliscono);
# 2. se lo stack è già installato, fa un backup prima di toccare qualcosa;
# 3. costruisce le immagini dipemat-backend e dipemat-web con il tag APP_VERSION di .env;
# 4. avvia lo stack con docker-compose.yml della radice e aspetta che sia sano.
set -eu

cd "$(dirname "$0")/.."
COMPOSE="docker compose -f docker-compose.yml"
[ -f docker/secrets/login_cookie_secret.txt ] && export LOGIN_SESSION_COOKIE_SECRET="$(cat docker/secrets/login_cookie_secret.txt)"

echo "### Controlli preliminari"
sh deploy/preflight.sh

version=$(sed -n 's/^APP_VERSION=//p' .env | tail -n 1)
domain=$(sed -n 's/^DOMAIN=//p' .env | tail -n 1)

# Stack già installato = esiste il volume del database del progetto "dipemat".
if docker volume inspect dipemat_pgdata >/dev/null 2>&1; then
  echo "### Backup prima dell'aggiornamento"
  $COMPOSE --profile ops run --rm backup
else
  echo "### Primo avvio: nessun backup da fare"
fi

echo "### Build delle immagini (APP_VERSION=$version)"
$COMPOSE build migrator web

echo "### Avvio dello stack"
# Ordine imposto dal compose: db -> zitadel -> zitadel-login; db -> migrator -> api, worker -> web -> proxy.
# Al primo avvio Zitadel si inizializza (1-2 minuti) e Caddy chiede i certificati Let's Encrypt.
if ! $COMPOSE up -d --wait --wait-timeout 600; then
  echo
  echo "Lo stack non è diventato sano. Stato e ultimi log:"
  $COMPOSE ps -a
  $COMPOSE logs --tail 60 migrator zitadel zitadel-login api web proxy
  exit 1
fi

# Il container del proxy non viene ricreato se cambia solo il Caddyfile: ricarica la configurazione.
echo "### Ricarica del Caddyfile"
$COMPOSE exec -T proxy caddy reload --config /etc/caddy/Caddyfile --adapter caddyfile

$COMPOSE ps
echo
echo "Deploy completato: https://$domain (identità: https://auth.$domain)"
