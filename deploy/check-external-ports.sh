#!/bin/sh
# Verifica: "dall'esterno sono aperte solo le porte 80 e 443".
# Da lanciare da una macchina FUORI dal server (il PC di sviluppo, Git Bash o Linux), non dal server stesso:
#
#   sh deploy/check-external-ports.sh app.esempio.it
#
# Con nmap installato scansiona tutte le 65535 porte TCP; senza nmap prova le porte più comuni (incluse 5432, 8080,
# 3000 dei servizi interni) con curl. Se SSH è stato limitato a un IP (prepare-host.sh, SSH_ALLOW_FROM), lanciare
# la verifica da un IP DIVERSO: da quello dell'amministratore la 22 risulta giustamente aperta.
set -eu

host=${1:?Uso: sh deploy/check-external-ports.sh <dominio>}
expected="80 443"

if command -v nmap >/dev/null 2>&1; then
  echo "Scansione completa delle porte TCP di $host con nmap (alcuni minuti)..."
  open=$(nmap -Pn -p- -T4 --open "$host" | awk -F/ '/^[0-9]+\/tcp +open/{print $1}' | tr '\n' ' ' | sed 's/ $//')
else
  echo "nmap non trovato: controllo delle porte più comuni con una connessione TCP (bash /dev/tcp)."
  command -v bash >/dev/null 2>&1 || { echo "Serve bash (Git Bash su Windows) oppure nmap."; exit 2; }
  open=""
  for p in 21 22 25 53 80 110 143 443 465 587 993 995 2375 2376 3000 3306 5432 6379 8000 8080 8443 9000 9090 27017; do
    # Connessione riuscita entro 4 secondi = porta aperta; rifiutata o filtrata dal firewall = chiusa.
    if timeout 4 bash -c "exec 3<>/dev/tcp/$host/$p" 2>/dev/null; then open="${open:+$open }$p"; fi
  done
fi

echo "Porte aperte: ${open:-nessuna}"
if [ "$open" = "$expected" ]; then
  echo "OK: dall'esterno sono aperte solo 80 e 443."
  exit 0
fi
echo "ATTENZIONE: atteso '$expected'. Se c'è anche 22, SSH non è limitato all'IP dell'amministratore (deploy/README.md, 'Porte aperte')."
exit 1
