#!/usr/bin/env bash
# Travail 13a : test de restauration mensuel. Une sauvegarde jamais restaurée ne compte pas.
# Restaure la sauvegarde la plus récente dans une base JETABLE puis vérifie qu'elle contient des données.
# GENIESOFT_RESTAURATION_URL : postgres://… d'un serveur de test (JAMAIS la production). La base geniesoft_test_restauration y est recréée.
set -euo pipefail
: "${GENIESOFT_RESTAURATION_URL:?GENIESOFT_RESTAURATION_URL manquant (serveur de test)}"
: "${GENIESOFT_SAUVEGARDE_CLE:?GENIESOFT_SAUVEGARDE_CLE manquante}"
DIR="${GENIESOFT_SAUVEGARDE_DIR:-/var/backups/geniesoft}"
BASE=geniesoft_test_restauration

dernier="$(ls -1t "$DIR"/jour/geniesoft_*.dump.gpg | head -1)"
[ -n "$dernier" ] || { echo "ÉCHEC : aucune sauvegarde trouvée dans $DIR/jour."; exit 1; }

psql "$GENIESOFT_RESTAURATION_URL" -v ON_ERROR_STOP=1 -c "DROP DATABASE IF EXISTS $BASE" -c "CREATE DATABASE $BASE"
cible="${GENIESOFT_RESTAURATION_URL%/*}/$BASE"
gpg --batch --decrypt --passphrase-fd 3 "$dernier" 3<<<"$GENIESOFT_SAUVEGARDE_CLE" \
  | pg_restore --no-owner --exit-on-error --dbname="$cible"

etablissements=$(psql "$cible" -tA -c "SELECT count(*) FROM etablissement")
eleves=$(psql "$cible" -tA -c "SELECT count(*) FROM eleve")
psql "$GENIESOFT_RESTAURATION_URL" -c "DROP DATABASE $BASE" >/dev/null
if [ "$etablissements" -gt 0 ]; then
  echo "Restauration réussie de $(basename "$dernier") : $etablissements école(s), $eleves élève(s)."
else
  echo "ÉCHEC : la sauvegarde $(basename "$dernier") se restaure mais ne contient aucune école."; exit 1
fi
