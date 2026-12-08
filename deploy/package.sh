#!/bin/sh
# Prepara il pacchetto da copiare sul server (deploy/README.md, passo 3). Si lancia sulla macchina di sviluppo,
# dalla radice del progetto (Git Bash su Windows, oppure Linux/macOS):
#
#   sh deploy/package.sh            # pacchetto del commit corrente (HEAD)
#   sh deploy/package.sh v0.1.0     # pacchetto di un tag o di un commit preciso
#
# Il pacchetto contiene solo i file versionati in git: niente segreti (docker/secrets/), niente .env, niente
# node_modules, bin/ o obj/. Le modifiche non committate NON entrano: lo script avvisa se ce ne sono.
set -eu

cd "$(dirname "$0")/.."
ref=${1:-HEAD}

if [ "$ref" = "HEAD" ] && [ -n "$(git status --porcelain)" ]; then
  echo "ATTENZIONE: ci sono modifiche non committate, che non saranno nel pacchetto:"
  git status --short
  echo
fi

version=$(sed -n 's/^APP_VERSION=//p' deploy/env.production.example | tail -n 1 | tr -d '\r')
commit=$(git rev-parse --short "$ref")
mkdir -p deploy/dist
out="deploy/dist/dipemat-${version}-${commit}.tar.gz"

# --prefix: tutto dentro dipemat/, così sul server si estrae in /opt con "tar -xzf ... -C /opt".
git archive --format=tar.gz --prefix=dipemat/ -o "$out" "$ref"

# Controllo: nessun segreto, .env o chiave privata nel pacchetto.
if tar -tzf "$out" | grep -E '(/\.env$|/\.env\.local$|\.pem$|^dipemat/docker/secrets/.+)' \
   | grep -vE 'docker/secrets/(README\.md|generate-secrets\.sh)$'; then
  echo "ERRORE: il pacchetto contiene file che non devono uscire dalla macchina (vedi sopra). Pacchetto cancellato."
  rm -f "$out"
  exit 1
fi

sha=$(sha256sum "$out" | cut -d' ' -f1)
echo "Pacchetto pronto: $out"
echo "SHA-256: $sha"
echo
echo "Copia sul server (esempio):"
echo "  scp $out <utente>@<server>:/tmp/"
echo "Poi sul server: deploy/README.md, passo 3."
