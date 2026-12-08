#!/bin/sh
# Prepara un server Ubuntu/Debian appena creato (deploy/README.md, passo 2). Da eseguire UNA volta, come root:
#
#   sudo sh deploy/prepare-host.sh
#
# Fa tre cose, ognuna solo se manca:
#   1. installa Docker Engine e il plugin compose dal repository ufficiale di Docker;
#   2. attiva il firewall ufw: in ingresso solo SSH, 80/tcp, 443/tcp e 443/udp (HTTP/3);
#   3. attiva gli aggiornamenti di sicurezza automatici del sistema (unattended-upgrades).
#
# SSH resta aperto (altrimenti si perde l'accesso al server). Per avere dall'esterno SOLO 80 e 443.
# Per avere dall'esterno solo 80 e 443, limitare SSH al proprio IP: SSH_ALLOW_FROM=<ip-amministratore> sudo -E sh deploy/prepare-host.sh
# (oppure con il firewall del pannello del provider). Vedi deploy/README.md, "Porte aperte".
set -eu

[ "$(id -u)" -eq 0 ] || { echo "Eseguire come root (sudo)."; exit 1; }
. /etc/os-release
case "$ID" in ubuntu|debian) ;; *) echo "Sistema $ID non previsto: installare Docker a mano (docs.docker.com/engine/install)."; exit 1;; esac

echo "== 1/3 Docker"
if command -v docker >/dev/null 2>&1 && docker compose version >/dev/null 2>&1; then
  echo "Docker già installato: $(docker --version)"
else
  apt-get update
  apt-get install -y ca-certificates curl gnupg
  install -m 0755 -d /etc/apt/keyrings
  curl -fsSL "https://download.docker.com/linux/$ID/gpg" -o /etc/apt/keyrings/docker.asc
  chmod a+r /etc/apt/keyrings/docker.asc
  echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/$ID $VERSION_CODENAME stable" \
    > /etc/apt/sources.list.d/docker.list
  apt-get update
  apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
  systemctl enable --now docker
  echo "Installato: $(docker --version)"
fi

echo "== 2/3 Firewall (ufw)"
apt-get install -y ufw >/dev/null
ufw default deny incoming
ufw default allow outgoing
if [ -n "${SSH_ALLOW_FROM:-}" ]; then
  ufw allow from "$SSH_ALLOW_FROM" to any port 22 proto tcp
  echo "SSH consentito solo da $SSH_ALLOW_FROM"
else
  ufw allow 22/tcp
  echo "SSH aperto a tutti (vedi le note in testa allo script per limitarlo)"
fi
ufw allow 80/tcp
ufw allow 443/tcp
ufw allow 443/udp
ufw --force enable
ufw status verbose
# Nota: Docker scrive le proprie regole iptables per le porte pubblicate e non passa da ufw. Nel compose di
# produzione l'unico servizio con porte è il proxy (80/443), quindi non si apre nulla in più. Mai usare in
# produzione backend/docker-compose.yml (è solo per lo sviluppo): deploy/deploy.sh usa sempre -f docker-compose.yml.

echo "== 3/3 Aggiornamenti di sicurezza automatici"
apt-get install -y unattended-upgrades >/dev/null
dpkg-reconfigure -f noninteractive unattended-upgrades

echo
echo "Server pronto. Passo successivo: deploy/README.md, passo 3 (copia del progetto in /opt/dipemat)."
