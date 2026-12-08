#!/bin/sh
# Aggiorna il server con un commit, dal PC di sviluppo (Git Bash), in un solo comando:
# pacchetto (package.sh) -> copia in /tmp sul server -> estrazione in /opt/dipemat -> APP_VERSION -> deploy.sh.
# Lo lancia in automatico l'hook .githooks/pre-push quando si fa push di main; a mano:
#
#   sh deploy/push-deploy.sh            # commit corrente (HEAD)
#   sh deploy/push-deploy.sh <commit>   # un commit o un tag preciso
#
# Server: git config dipemat.deployServer ubuntu@<ip>   (configurazione locale, non versionata)
# .env e docker/secrets/ sul server non vengono toccati; APP_VERSION viene preso dal pacchetto
# (deploy/env.production.example), quindi per una nuova versione basta aggiornarlo nel repository.
# Il primo deploy si fa a mano (deploy/README.md): servono .env e segreti già presenti sul server.
set -eu

cd "$(dirname "$0")/.."
ref=${1:-HEAD}
server=${DIPEMAT_SERVER:-$(git config --get dipemat.deployServer || true)}
if [ -z "$server" ]; then
  echo "Server non configurato: git config dipemat.deployServer ubuntu@<ip-del-server>"
  exit 1
fi

echo "### Pacchetto di $(git rev-parse --short "$ref")"
out=$(sh deploy/package.sh "$ref" | sed -n 's/^Pacchetto pronto: //p')
[ -n "$out" ] && [ -f "$out" ] || { echo "Pacchetto non creato."; exit 1; }
name=$(basename "$out")

echo "### Copia su $server:/tmp/$name"
scp -q "$out" "$server:/tmp/$name"

echo "### Aggiornamento e deploy sul server (alcuni minuti)"
# -t: terminale interattivo, nel caso sudo chieda la password.
ssh -t "$server" "set -eu
  [ -f /opt/dipemat/.env ] || { echo 'Manca /opt/dipemat/.env: fare prima il primo deploy (deploy/README.md).'; exit 1; }
  # tar estrae SOPRA i file esistenti e non cancella quelli tolti dal repository. .deploy-manifest elenca i file
  # del pacchetto precedente: quelli che non sono nel nuovo vengono cancellati. I file non versionati
  # (.env, docker/secrets/) non sono mai nell'elenco.
  new=\$(mktemp)
  tar -tzf /tmp/$name | grep -v '/\$' | sort > \"\$new\"
  if [ -f /opt/dipemat/.deploy-manifest ]; then
    sort /opt/dipemat/.deploy-manifest | comm -23 - \"\$new\" | while IFS= read -r f; do
      echo \"Rimosso (non più nel repository): \$f\"
      sudo rm -f \"/opt/\$f\"
    done
  fi
  sudo tar -xzf /tmp/$name -C /opt
  sudo cp \"\$new\" /opt/dipemat/.deploy-manifest
  rm -f \"\$new\" /tmp/$name
  cd /opt/dipemat
  v=\$(sed -n 's/^APP_VERSION=//p' deploy/env.production.example | tail -n 1 | tr -d '\r')
  sudo sed -i \"s/^APP_VERSION=.*/APP_VERSION=\$v/\" .env
  echo \"APP_VERSION=\$v\"
  sudo sh deploy/deploy.sh"

echo "### Server aggiornato con $name"
