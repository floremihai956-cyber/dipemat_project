#!/usr/bin/env sh
# Genera i segreti mancanti in docker/secrets/ (primo deploy). Non sovrascrive file esistenti.
# Uso (dalla radice del progetto): sh docker/secrets/generate-secrets.sh
set -eu

dir="$(cd "$(dirname "$0")" && pwd)"
cd "$dir"

# \r: l'openssl di Git for Windows scrive CRLF; un \r finale renderebbe la password diversa per chi non fa trim.
random() { openssl rand -base64 "$1" | tr -d '\r\n=+/' | cut -c1-"$2"; }

write_random() {
  file="$1"; length="$2"
  if [ ! -f "$file" ]; then
    printf '%s' "$(random 48 "$length")" > "$file"
    echo "creato $file"
  fi
}

write_random db_password.txt 40
write_random zitadel_db_password.txt 40
write_random login_cookie_secret.txt 48
# Master key di Zitadel: esattamente 32 caratteri, senza a capo. Non si può cambiare dopo il primo avvio.
write_random zitadel_masterkey.txt 32

# Password del primo amministratore: maiuscole, minuscole, cifre e simboli (policy di Zitadel).
if [ ! -f admin_password.txt ]; then
  printf 'Dm-%s-9a!' "$(random 32 20)" > admin_password.txt
  echo "creato admin_password.txt (username: dipemat-admin)"
fi

# Zitadel si collega come superutente "dipemat" solo per creare al primo avvio il proprio database e utente.
if [ ! -f zitadel_config.yaml ]; then
  cat > zitadel_config.yaml <<YAML
Database:
  postgres:
    User:
      Password: "$(cat zitadel_db_password.txt)"
    Admin:
      Username: dipemat
      Password: "$(cat db_password.txt)"
YAML
  echo "creato zitadel_config.yaml"
fi

# Primo avvio di Zitadel: organizzazione, primo amministratore (IAM_OWNER) e due utenti macchina con token
# in volumi separati: dipemat-bootstrap (IAM_OWNER, per configurare progetto e client OIDC) e
# dipemat-login (IAM_LOGIN_CLIENT, per le pagine di login).
if [ ! -f zitadel_steps.yaml ]; then
  cat > zitadel_steps.yaml <<YAML
FirstInstance:
  InstanceName: Dipemat Segreteria
  DefaultLanguage: it
  PatPath: /zitadel/bootstrap/bootstrap.pat
  LoginClientPatPath: /zitadel/login/login-client.pat
  Org:
    Name: Dipemat
    Human:
      UserName: dipemat-admin
      FirstName: Amministrazione
      LastName: Dipemat
      PreferredLanguage: it
      Password: "$(cat admin_password.txt)"
      PasswordChangeRequired: false
    Machine:
      Machine:
        Username: dipemat-bootstrap
        Name: Dipemat bootstrap
      Pat:
        ExpirationDate: "2028-12-31T23:59:59Z"
    LoginClient:
      Machine:
        Username: dipemat-login
        Name: Dipemat pagine di login
      Pat:
        ExpirationDate: "2028-12-31T23:59:59Z"
YAML
  echo "creato zitadel_steps.yaml"
fi

# I container girano come utenti non root: i file devono essere leggibili (la cartella va a 700 con preflight.sh).
chmod 644 ./*.txt ./*.yaml 2>/dev/null || true
echo "Segreti pronti in $dir"
