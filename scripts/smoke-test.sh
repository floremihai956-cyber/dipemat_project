#!/bin/sh
# Test di fumo dopo ogni deploy, sulla macchina dello stack: sh scripts/smoke-test.sh
# Controlla API e database, portale, servizio di identità e pagine di login attraverso il proxy.
set -eu

cd "$(dirname "$0")/.."
if [ -z "${DOMAIN:-}" ] && [ -f .env ]; then DOMAIN=$(sed -n 's/^DOMAIN=//p' .env | tail -n 1); fi
DOMAIN=${DOMAIN:-localhost}
CURL="curl -fsS --max-time 15"
# In locale Caddy usa la propria CA: solo lì si accetta un certificato non pubblico.
[ "$DOMAIN" = "localhost" ] && CURL="$CURL -k"

echo "1/4 API e database";        $CURL -o /dev/null "https://$DOMAIN/api/v1/health"; echo "    ok"
echo "2/4 portale";               $CURL -o /dev/null "https://$DOMAIN/"; echo "    ok"
echo "3/4 OpenID Connect";        $CURL "https://auth.$DOMAIN/.well-known/openid-configuration" | grep -q "\"issuer\":\"https://auth.$DOMAIN\""; echo "    ok"
echo "4/4 pagine di login";       $CURL -o /dev/null "https://auth.$DOMAIN/ui/v2/login/healthy"; echo "    ok"
echo "Test di fumo superati su https://$DOMAIN."
