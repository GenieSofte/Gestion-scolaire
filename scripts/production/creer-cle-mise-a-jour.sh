#!/usr/bin/env bash
# Audit S2 : crée, UNE SEULE FOIS, la paire de clés qui signe les mises à jour des postes.
#  - clé privée : chiffrée (AES-256) par une phrase que vous choisissez ; à garder en DEUX copies hors du serveur
#    (votre PC + une clé USB rangée à part). Perdue = plus de mise à jour automatique ; divulguée = fausses mises à jour possibles.
#  - clé publique : écrite dans src/GenieSoft.MiseAJour.Service/SignatureMiseAJour.cs (poste et service la reçoivent à la compilation).
# Usage : scripts/production/creer-cle-mise-a-jour.sh /chemin/hors/depot/cle-mise-a-jour.pem
set -euo pipefail
cible="${1:?Indiquez où écrire la clé privée (hors du dépôt), ex. ~/cles-geniesoft/cle-mise-a-jour.pem}"
depot="$(cd "$(dirname "$0")/../.." && pwd)"
case "$(realpath -m "$cible")" in "$depot"/*) echo "Refusé : la clé privée ne doit jamais être dans le dépôt." >&2; exit 1;; esac
[ -e "$cible" ] && { echo "Refusé : $cible existe déjà (une seule clé, ne pas l'écraser)." >&2; exit 1; }
mkdir -p "$(dirname "$cible")"
umask 077
# Demande la phrase de chiffrement deux fois (jamais en argument : elle resterait dans l'historique).
openssl genpkey -algorithm EC -pkeyopt ec_paramgen_curve:P-256 -aes-256-cbc -out "$cible"
publique="$(openssl pkey -in "$cible" -pubout -outform DER | base64 -w0)"
fichier="$depot/src/GenieSoft.MiseAJour.Service/SignatureMiseAJour.cs"
sed -i "s|public const string ClePublique = \"[^\"]*\";|public const string ClePublique = \"$publique\";|" "$fichier"
grep -q "$publique" "$fichier" || { echo "Échec : la clé publique n'a pas été écrite dans $fichier." >&2; exit 1; }
echo "Clé privée : $cible (chiffrée). Faites-en une 2e copie hors de cette machine."
echo "Clé publique écrite dans $fichier : recompilez et livrez le poste ET le service."
