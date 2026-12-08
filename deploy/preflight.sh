#!/bin/sh
# Controlli prima del deploy (deploy/README.md, passo 5). Sul server, dalla radice del progetto (/opt/dipemat):
#
#   sh deploy/preflight.sh
#
# Non modifica nulla, a parte stringere i permessi della cartella docker/secrets/. Esce con 0 solo se è tutto a posto.
set -u

cd "$(dirname "$0")/.."
errors=0
ok()   { echo "  ok    $1"; }
fail() { echo "  ERRORE $1"; errors=$((errors + 1)); }
warn() { echo "  nota  $1"; }

echo "== Docker"
if docker compose version >/dev/null 2>&1; then ok "$(docker compose version | head -n 1)"; else fail "Docker o il plugin compose mancano (deploy/prepare-host.sh)"; fi

echo "== .env"
if [ ! -f .env ]; then
  fail ".env mancante: cp deploy/env.production.example .env e completare DOMAIN"
  DOMAIN=""
else
  DOMAIN=$(sed -n 's/^DOMAIN=//p' .env | tail -n 1)
  case "$DOMAIN" in
    ""|localhost) fail "DOMAIN in .env è vuoto o localhost" ;;
    http*|*/*|auth.*) fail "DOMAIN deve essere solo il nome (es. app.esempio.it), senza https://, / o auth." ;;
    *) ok "DOMAIN=$DOMAIN" ;;
  esac
  for key in PGVECTOR_VERSION DOTNET_VERSION NODE_VERSION CADDY_VERSION ZITADEL_VERSION APP_VERSION; do
    value=$(sed -n "s/^$key=//p" .env | tail -n 1)
    if [ -z "$value" ] || [ "$value" = "latest" ]; then fail "$key mancante o 'latest' in .env"; fi
  done
fi

echo "== Segreti (docker/secrets/)"
for f in db_password.txt admin_password.txt zitadel_masterkey.txt zitadel_db_password.txt login_cookie_secret.txt \
         zitadel_config.yaml zitadel_steps.yaml; do
  if [ -s "docker/secrets/$f" ]; then ok "$f"; else fail "$f mancante o vuoto (sh docker/secrets/generate-secrets.sh)"; fi
done
if [ -f docker/secrets/zitadel_masterkey.txt ]; then
  len=$(wc -c < docker/secrets/zitadel_masterkey.txt | tr -d ' ')
  [ "$len" -eq 32 ] && ok "master key di Zitadel di 32 caratteri" || fail "zitadel_masterkey.txt deve avere esattamente 32 caratteri, senza a capo (ne ha $len)"
fi
if grep -l "$(printf '\r')" docker/secrets/*.txt docker/secrets/*.yaml >/dev/null 2>&1; then
  fail "alcuni segreti hanno fine riga Windows (CRLF): rigenerarli sul server"
fi
# La cartella non deve essere leggibile da altri utenti della macchina (i container leggono i file tramite Docker).
chmod 700 docker/secrets 2>/dev/null && ok "permessi di docker/secrets/ = 700" || warn "impossibile impostare i permessi 700 su docker/secrets/"

echo "== Configurazione compose"
if docker compose -f docker-compose.yml config -q 2>/tmp/dipemat-config.err; then
  ok "docker compose config valido"
else
  fail "docker compose config non valido:"; cat /tmp/dipemat-config.err
fi
if docker compose -f docker-compose.yml config --images 2>/dev/null | grep -q ':latest$'; then
  fail "un'immagine usa il tag latest"
fi
published=$(docker compose -f docker-compose.yml config 2>/dev/null | grep -E '^\s+published: ' | sed 's/.*published: "\{0,1\}\([0-9]*\).*/\1/' | sort -u | tr '\n' ' ')
if [ "$published" = "443 80 " ]; then ok "porte pubblicate: 80 443 (solo il proxy)"; else fail "porte pubblicate inattese: $published"; fi

echo "== Porte 80 e 443 libere sull'host"
for p in 80 443; do
  if ss -ltnH "sport = :$p" 2>/dev/null | grep -q .; then
    if docker compose -f docker-compose.yml ps proxy 2>/dev/null | grep -q Up; then ok "porta $p usata dal proxy di Dipemat"; else fail "porta $p già occupata da un altro programma"; fi
  else ok "porta $p libera"; fi
done

echo "== DNS"
if [ -n "$DOMAIN" ] && [ "$DOMAIN" != "localhost" ]; then
  myip=$(ip -4 route get 1.1.1.1 2>/dev/null | sed -n 's/.* src \([0-9.]*\).*/\1/p')
  for host in "$DOMAIN" "auth.$DOMAIN"; do
    resolved=$(getent ahostsv4 "$host" | awk 'NR==1{print $1}')
    if [ -z "$resolved" ]; then fail "$host non risolve: manca il record DNS"
    elif [ "$resolved" = "$myip" ]; then ok "$host -> $resolved (questo server)"
    else warn "$host -> $resolved, IP locale $myip: va bene solo se il server è dietro NAT del provider con quell'IP pubblico"
    fi
  done
fi

echo "== Risorse"
mem=$(awk '/MemTotal/{printf "%d", $2/1024}' /proc/meminfo)
disk=$(df -Pm . | awk 'NR==2{print $4}')
[ "$mem" -ge 3800 ] && ok "RAM ${mem} MiB" || fail "RAM ${mem} MiB: servono almeno 4 GB"
[ "$disk" -ge 15000 ] && ok "disco libero ${disk} MiB" || fail "disco libero ${disk} MiB: servono almeno 15 GB"

echo
if [ "$errors" -eq 0 ]; then echo "Controlli superati: si può lanciare deploy/deploy.sh"; exit 0; fi
echo "$errors errori: correggerli prima del deploy."; exit 1
