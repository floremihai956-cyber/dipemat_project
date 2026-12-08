#!/bin/sh
# Attiva il deploy automatico al push di main. Sul PC, una volta per clone, dalla radice del progetto:
#
#   sh deploy/setup-sync.sh ubuntu@<ip-del-server>
#
# Imposta solo la configurazione git locale (non versionata) e controlla il server senza modificarlo.
set -eu

cd "$(dirname "$0")/.."
server=${1:?Uso: sh deploy/setup-sync.sh <utente>@<server>}

git config core.hooksPath .githooks
git config dipemat.deployServer "$server"
echo "Hook attivo: il push di main aggiorna $server."

echo "Controllo del server..."
if ssh -o ConnectTimeout=10 "$server" 'test -f /opt/dipemat/.env'; then
  echo "Server pronto. Da ora basta: git push"
else
  echo
  echo "ATTENZIONE: server non raggiungibile, oppure primo deploy non ancora fatto (manca /opt/dipemat/.env)."
  echo "Finché non è risolto il push di main viene annullato."
  echo "Primo deploy: deploy/commands.md. Push senza deploy: SKIP_DEPLOY=1 git push"
  exit 1
fi
