# Segreti Docker

I file di questa cartella **non vanno mai nel repository**: `.gitignore` li esclude, tranne questo README e lo script.

| File | Contenuto | Usato da |
|---|---|---|
| `db_password.txt` | password del superutente PostgreSQL `dipemat` | `db`, `migrator`, `api`, `worker`, `backup`; Zitadel solo al primo avvio |
| `zitadel_db_password.txt` | password dell'utente PostgreSQL `zitadel` | `zitadel_config.yaml`, `restore` |
| `zitadel_masterkey.txt` | master key di Zitadel, **esattamente 32 caratteri** | `zitadel` |
| `admin_password.txt` | password di `dipemat-admin`, valida solo al primo avvio | `zitadel_steps.yaml` |
| `login_cookie_secret.txt` | firma del cookie delle pagine di login | `deploy.sh` lo passa a `zitadel-login` |
| `zitadel_config.yaml`, `zitadel_steps.yaml` | configurazione e primo avvio di Zitadel | `zitadel` |

Generazione, dalla radice del progetto: `sh docker/secrets/generate-secrets.sh` (crea solo i file mancanti).

**Salvare subito una copia fuori dal server.** Senza `zitadel_masterkey.txt` un backup di Zitadel non è leggibile.

I token degli utenti macchina non stanno qui ma nei volumi `zitadel_bootstrap` (IAM_OWNER) e `zitadel_login`. Scadono il 31/12/2028.
