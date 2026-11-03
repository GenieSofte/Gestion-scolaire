#!/usr/bin/env bash
# seed-demo-epp-aigle.sh — remplit une école DÉJÀ PARAMÉTRÉE (pensé pour la démonstration d'EPP AIGLE) avec
# environ 50 élèves fictifs et ce qu'il faut autour pour une démonstration : classes, matières, formateurs,
# tuteurs, inscriptions, notes et bulletins de la période en cours, frais avec réductions, paiements
# et impayés, sessions d'examen.
#
# Différences avec seed-demo-complet.sh (gardé pour les tests de bout en bout) :
#  - NE MODIFIE PAS le paramétrage : année scolaire, périodes, niveaux, filières, statuts, types d'évaluation,
#    frais et tarifs sont lus tels que l'école les a saisis. S'il en manque, le module concerné le dit et s'arrête.
#  - Petit volume (--nb-eleves, 50 par défaut), noms nigériens, lieux de la région de Dosso.
#  - Mêmes garanties : passe par l'Api réelle, rejouable sans doublon, tolérant, reproductible (--graine).
#
# AVANT DE LANCER : synchronisez le poste où vous avez fait le paramétrage, pour que le serveur l'ait reçu.
# APRÈS : synchronisez de nouveau le poste pour qu'il reçoive les données créées.
#
# EXEMPLES
#   ./scripts/seed-demo-epp-aigle.sh --etablissement <guid> --api https://mon-api.onrender.com --autoriser-distant
#   ./scripts/seed-demo-epp-aigle.sh --etablissement <guid> --seulement finances      (relance d'un seul module)

set -uo pipefail
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

MODULES_ORDRE=(structure formateurs eleves affectations notes finances examens)

usage() {
  cat <<EOF
Usage : $(basename "$0") --etablissement GUID [options]

Cible
  --etablissement GUID       école à remplir (obligatoire)
  --utilisateur NOM          compte administrateur de l'école                  [admin]
  --mot-de-passe MDP         son mot de passe ; à défaut, variable ADMIN_MDP, sinon il est demandé
  --api URL                  adresse de l'Api                        [http://localhost:5139]
  --autoriser-distant        accepte une Api qui n'est pas sur cet ordinateur (Render...)

Contenu
  --nb-eleves N              nombre d'élèves                                    [50]
  --prefixe-matricule P      début des matricules de démonstration          [EPPA26-]
  --seulement m1,m2          ne lance que ces modules
  --sans m1,m2               lance tout sauf ces modules
  --graine N                 graine du hasard (mêmes noms, mêmes notes)        [2026]
  --oui                      ne demande pas de confirmation
  --aide                     cet écran

Modules (dans l'ordre) : ${MODULES_ORDRE[*]}
EOF
}

API="${API:-http://localhost:5139}"
ETAB_ID="${ETAB_ID:-}"
ADMIN_USER="${ADMIN_USER:-admin}"
ADMIN_MDP="${ADMIN_MDP:-}"
NB_ELEVES=50
PREFIXE="EPPA26-"
GRAINE="${GRAINE:-2026}"
SEULEMENT=""; SANS=""; OUI=0; DISTANT=0

while [ $# -gt 0 ]; do
  case "$1" in
    --etablissement) ETAB_ID="${2:-}"; shift ;;
    --utilisateur) ADMIN_USER="${2:-}"; shift ;;
    --mot-de-passe) ADMIN_MDP="${2:-}"; shift ;;
    --api) API="${2:-}"; shift ;;
    --nb-eleves) NB_ELEVES="${2:-}"; shift ;;
    --prefixe-matricule) PREFIXE="${2:-}"; shift ;;
    --seulement) SEULEMENT="${2:-}"; shift ;;
    --sans) SANS="${2:-}"; shift ;;
    --graine) GRAINE="${2:-}"; shift ;;
    --oui) OUI=1 ;;
    --autoriser-distant) DISTANT=1 ;;
    --aide|-h|--help) usage; exit 0 ;;
    *) echo "Option inconnue : $1 (voir --aide)" >&2; exit 2 ;;
  esac
  shift
done

for outil in curl jq md5sum date iconv; do
  command -v "$outil" >/dev/null 2>&1 || { echo "Outil requis introuvable : $outil" >&2; exit 2; }
done
API="${API%/}"
if ! [[ "$ETAB_ID" =~ ^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$ ]]; then
  echo "Précisez l'école : --etablissement GUID (son identifiant, visible dans le dashboard). Voir --aide." >&2; exit 2
fi
if ! [[ "$NB_ELEVES" =~ ^[0-9]+$ ]] || [ "$NB_ELEVES" -lt 1 ] || [ "$NB_ELEVES" -gt 999 ]; then
  echo "--nb-eleves doit être un nombre entre 1 et 999." >&2; exit 2
fi
if ! [[ "$PREFIXE" =~ ^[A-Za-z0-9-]{2,20}$ ]]; then
  echo "--prefixe-matricule : 2 à 20 lettres, chiffres ou tirets." >&2; exit 2
fi
if [[ ! "$API" =~ ^https?://(localhost|127\.0\.0\.1|\[::1\])(:|/|$) ]] && [ "$DISTANT" = 0 ]; then
  echo "REFUS : $API n'est pas une Api locale. Ajoutez --autoriser-distant si c'est voulu." >&2; exit 2
fi
if [[ "$API" =~ ^http:// ]] && [[ ! "$API" =~ ^http://(localhost|127\.0\.0\.1|\[::1\])(:|/|$) ]]; then
  echo "REFUS : une Api distante doit être en https (le mot de passe passerait en clair)." >&2; exit 2
fi
if [ -z "$ADMIN_MDP" ]; then
  [ -t 0 ] || { echo "Mot de passe manquant : --mot-de-passe ou variable ADMIN_MDP." >&2; exit 2; }
  printf 'Mot de passe de « %s » : ' "$ADMIN_USER"; read -rs ADMIN_MDP; echo
fi

# shellcheck source=/dev/null
source "$DIR/seed-demo/lib.sh"
source "$DIR/seed-demo/donnees.sh"
source "$DIR/seed-demo/rapport.sh"
source "$DIR/seed-demo/epp-aigle.sh"

TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT

printf '%sGénieSchool — remplissage de démonstration (école déjà paramétrée)%s\n' "$C_B" "$C_0"
printf 'Api : %s   élèves : %s   graine : %s\n' "$API" "$NB_ELEVES" "$GRAINE"

# Un serveur gratuit (Render) s'endort : on lui laisse jusqu'à 3 minutes pour se réveiller.
for essai in $(seq 1 12); do
  code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 20 "$API/api/diagnostic/adresse" 2>/dev/null || true)
  case "$code" in 000|502|503|504) [ "$essai" = 1 ] && echo "Le serveur se réveille, patientez…"; sleep 15 ;; *) break ;; esac
done
case "$code" in 000|502|503|504) echo "L'Api ne répond pas sur $API (HTTP ${code:-000})." >&2; exit 2 ;; esac

if ! connecter; then
  echo "Connexion impossible (utilisateur « $ADMIN_USER », établissement $ETAB_ID)." >&2
  echo "Vérifiez l'identifiant et le mot de passe. Un compte se verrouille après plusieurs échecs." >&2
  exit 2
fi
NOM_ECOLE=$(lecture /api/etablissement | jq -r '.nom // "?"')
printf 'Établissement : %s (%s)\n' "$NOM_ECOLE" "$ETAB_ID"

if [ "$OUI" = 0 ] && [ -t 0 ]; then
  printf 'Ajouter des données de démonstration dans « %s » ? [o/N] ' "$NOM_ECOLE"
  read -r rep
  case "$rep" in o|O|oui|OUI) ;; *) echo "Abandon."; exit 0 ;; esac
fi

DEBUT_GLOBAL=$SECONDS
numero=0
for m in "${MODULES_ORDRE[@]}"; do
  numero=$((numero + 1))
  lancer_module "$numero" "$m" "module_$m"
done

afficher_resume
cat <<EOF

À faire maintenant :
  1. Synchronisez le poste pour recevoir les données (élèves $PREFIXE…, formateurs FORM-…).
  2. Le salaire prévu des formateurs n'est pas rempli par ce script : définissez-le sur la fiche
     de 2 ou 3 formateurs (carte « Rémunération »), puis payez-en un pendant la démonstration.
  3. Répétez la démonstration avec le guide : docs/commercial/guide-demonstration-genieschool.pdf
EOF
total_echecs=0
for l in "${RAPPORT_MODULES[@]}"; do IFS='|' read -r _ _ _ e _ <<<"$l"; total_echecs=$((total_echecs + e)); done
[ "$total_echecs" -gt 0 ] && exit 1
exit 0
