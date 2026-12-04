#!/usr/bin/env bash
# Travail 13a : sauvegarde nocturne chiffrée de PostgreSQL, rotation 7 jours / 4 semaines / 12 mois, copie hors serveur.
# À lancer chaque nuit (cron : 30 2 * * * /chemin/sauvegarde-base.sh >> /var/log/geniesoft-sauvegarde.log 2>&1).
# Variables (jamais dans git) :
#   GENIESOFT_PG_URL           chaîne postgres://… (rôle en lecture suffisant)
#   GENIESOFT_SAUVEGARDE_CLE   phrase de chiffrement (gpg symétrique, AES256) — à garder AUSSI hors du serveur
#   GENIESOFT_SAUVEGARDE_DIR   dossier local (défaut /var/backups/geniesoft)
#   GENIESOFT_SAUVEGARDE_DISTANT  cible rclone hors serveur, ex. « b2:geniesoft-sauvegardes » (facultatif mais recommandé)
set -euo pipefail
: "${GENIESOFT_PG_URL:?GENIESOFT_PG_URL manquant}"
: "${GENIESOFT_SAUVEGARDE_CLE:?GENIESOFT_SAUVEGARDE_CLE manquante}"
DIR="${GENIESOFT_SAUVEGARDE_DIR:-/var/backups/geniesoft}"
mkdir -p "$DIR/jour" "$DIR/semaine" "$DIR/mois"
umask 077

horodatage="$(date +%Y-%m-%d_%H%M)"
fichier="$DIR/jour/geniesoft_$horodatage.dump.gpg"
tmp="$fichier.partiel"

# Format custom (-Fc) : compressé, restaurable table par table. Le fichier n'existe sous son vrai nom qu'une fois complet.
pg_dump --format=custom --no-owner --dbname="$GENIESOFT_PG_URL" \
  | gpg --batch --yes --symmetric --cipher-algo AES256 --passphrase-fd 3 -o "$tmp" 3<<<"$GENIESOFT_SAUVEGARDE_CLE"
mv "$tmp" "$fichier"
taille=$(du -h "$fichier" | cut -f1)

# Copie hebdomadaire (dimanche) et mensuelle (le 1er).
[ "$(date +%u)" = 7 ] && cp "$fichier" "$DIR/semaine/"
[ "$(date +%d)" = 01 ] && cp "$fichier" "$DIR/mois/"

# Rotation : on garde les N plus récentes de chaque niveau.
garder() { ls -1t "$1"/*.dump.gpg 2>/dev/null | tail -n +"$(( $2 + 1 ))" | xargs -r rm -f; }
garder "$DIR/jour" 7
garder "$DIR/semaine" 4
garder "$DIR/mois" 12

if [ -n "${GENIESOFT_SAUVEGARDE_DISTANT:-}" ]; then
  rclone copy "$DIR" "$GENIESOFT_SAUVEGARDE_DISTANT" --include "*.dump.gpg"
  echo "Sauvegarde du $(date +%d/%m) faite ($taille), copiée hors du serveur."
else
  echo "Sauvegarde du $(date +%d/%m) faite ($taille). ATTENTION : aucune copie hors du serveur (GENIESOFT_SAUVEGARDE_DISTANT vide)."
fi
