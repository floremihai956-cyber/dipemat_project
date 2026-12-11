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
envval() { [ -f .env ] && sed -n "s/^$1=//p" .env | tail -n 1; }
scheme=$(envval SITE_SCHEME); scheme=${scheme:-https}
http_pub=$(envval PROXY_HTTP_PUBLISH); http_pub=${http_pub:-80}
https_pub=$(envval PROXY_HTTPS_PUBLISH); https_pub=${https_pub:-443}
http_port=${http_pub##*:}; https_port=${https_pub##*:}
published=$(docker compose -f docker-compose.yml config 2>/dev/null | grep -E '^\s+published: ' | sed 's/.*published: "\{0,1\}\([0-9]*\).*/\1/' | sort -u | tr '\n' ' ')
expected=$(printf '%s\n%s\n' "$http_port" "$https_port" | sort -u | tr '\n' ' ')
if [ "$published" = "$expected" ]; then ok "porte pubblicate: $expected(solo il proxy)"; else fail "porte pubblicate inattese: $published(attese: $expected)"; fi

case "$scheme" in
  https)
    echo "== Modalità proxy: diretta (Caddy su 80/443, certificati Let's Encrypt)"
    if [ "$http_port" = 80 ] && [ "$https_port" = 443 ] && [ "$http_pub" = 80 ] && [ "$https_pub" = 443 ]; then ok "Caddy pubblicato su 80 e 443"
    else fail "con SITE_SCHEME=https Caddy deve stare su 80 e 443 (Let's Encrypt verifica solo lì): togliere PROXY_HTTP_PUBLISH/PROXY_HTTPS_PUBLISH o usare SITE_SCHEME=http dietro un altro proxy"; fi ;;
  http)
    echo "== Modalità proxy: dietro un altro proxy (HTTP su $http_pub)"
    # Docker scavalca il firewall: una porta pubblicata su tutte le interfacce sarebbe raggiungibile in chiaro da Internet.
    # Ammessi solo indirizzi locali o privati: 127.0.0.1 (proxy installato sul server) o il gateway di una rete
    # Docker (proxy in un container, es. 172.18.0.1).
    for pub in "$http_pub" "$https_pub"; do
      case "$pub" in
        127.*:*|10.*:*|192.168.*:*|172.1[6-9].*:*|172.2[0-9].*:*|172.3[01].*:*) ok "$pub solo locale" ;;
        *) fail "$pub deve essere legato a un indirizzo locale (es. 127.0.0.1:81 o 172.18.0.1:81), altrimenti Dipemat è raggiungibile da Internet in HTTP" ;;
      esac
    done
    tp=$(envval TRUSTED_PROXIES)
    [ -n "$tp" ] && ok "TRUSTED_PROXIES=$tp" || warn "TRUSTED_PROXIES vuoto: Caddy ignorerà X-Forwarded-For/Proto del proxy davanti (dietro edge: 172.30.0.2/32)"
    edge_net=$(envval EDGE_NETWORK)
    if [ -n "$edge_net" ]; then
      if docker network inspect "$edge_net" >/dev/null 2>&1; then ok "rete del proxy comune '$edge_net' presente"
      else fail "rete '$edge_net' mancante: docker network create --subnet 172.30.0.0/24 --ip-range 172.30.0.128/25 $edge_net"; fi
      [ "$(envval EDGE_EXTERNAL)" = true ] || fail "con EDGE_NETWORK serve anche EDGE_EXTERNAL=true"
    fi
    for p in 80 443; do
      if ss -ltnH "sport = :$p" 2>/dev/null | grep -q .; then ok "porta $p tenuta dall'altro proxy"; else warn "nessuno ascolta sulla porta $p: l'altro proxy è attivo?"; fi
    done ;;
  *) fail "SITE_SCHEME deve essere https o http (è '$scheme')" ;;
esac

echo "== Porte del proxy di Dipemat libere sull'host ($http_port, $https_port)"
for p in $http_port $https_port; do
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
