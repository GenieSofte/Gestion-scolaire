#!/usr/bin/env bash
# seed-demo-complet.sh — peuple un établissement de DÉMONSTRATION avec des données
# réalistes pour TOUS les modules de GénieSchool, afin de tester l'application de
# A à Z sans rien saisir à la main.
#
# Successeur de scripts/seed-demo-data.sh (conservé tel quel) : couvre les 61
# ressources de l'Api au lieu de 33, et corrige ce qui a cassé depuis le 6 octobre
# (création d'utilisateurs avec rôle et mot de passe généré, frais, présences par
# cours, réductions, paiements groupés, documents enseignant...).
#
# GARANTIES
#  - Passe uniquement par l'Api réelle (aucune écriture SQL) : règles métier, droits
#    et journal d'audit s'appliquent pour de bon.
#  - REJOUABLE : chaque donnée a une clé naturelle ; relancer ne duplique rien et
#    complète ce qui manque (après une panne, par exemple).
#  - TOLÉRANT : un échec dans un module est rapporté sans arrêter les suivants.
#  - REPRODUCTIBLE : --graine N donne les mêmes données.
#  - SÛR : refuse une Api distante sans --autoriser-distant, demande confirmation.
#
# EXEMPLES
#   ./scripts/seed-demo-complet.sh --creer-ecole "GénieSchool — École de démonstration"
#   ./scripts/seed-demo-complet.sh --etablissement <guid> --mot-de-passe 'Mon-MdP-admin'
#   ./scripts/seed-demo-complet.sh --etablissement <guid> --seulement finances,examens
#   ./scripts/seed-demo-complet.sh --etablissement <guid> --volume rapide --oui
#
# Voir --aide pour toutes les options.

set -uo pipefail
DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

MODULES_ORDRE=(parametres referentiels structure enseignants eleves inscriptions affectations edt
               presences vie-scolaire notes finances bulletins examens stages documents
               utilisateurs synchro verification)

usage() {
  cat <<EOF
Usage : $(basename "$0") [options]

Cible
  --creer-ecole "Nom"        crée une NOUVELLE école (amorçage) puis la peuple
  --etablissement GUID       peuple une école existante
  --utilisateur NOM          compte administrateur de l'école          [admin]
  --mot-de-passe MDP         mot de passe de ce compte      [MotDePasseSolide123!]
  --api URL                  adresse de l'Api                [http://localhost:5139]

Contenu
  --volume rapide|standard|complet   quantité de données               [standard]
        rapide   ~70 élèves,  14 enseignants, 8 classes     (quelques minutes)
        standard ~200 élèves, 30 enseignants, 14 niveaux
        complet  ~400 élèves, 50 enseignants, 19 niveaux, 3 classes/niveau
  --seulement m1,m2          ne lance que ces modules
  --sans m1,m2               lance tout sauf ces modules
  --graine N                 graine du hasard (mêmes données)                [2026]
  --mdp-demo MDP             mot de passe des comptes de démonstration
                             (secrétariat, comptable...)     [MotDePasseSolide123!]

Sécurité et sortie
  --oui                      ne demande pas de confirmation
  --autoriser-distant        accepte une Api qui n'est pas sur localhost
  --rapport FICHIER          plan de test généré (Markdown)
                             [scripts/seed-demo/sortie/plan-de-test-<8 premiers caractères du GUID>.md,
                              suffixe -partiel avec --seulement / --sans]
  --cle-amorcage CLE         clé d'amorçage (--creer-ecole)  [clé de développement]
  --aide                     cet écran

Modules (dans l'ordre) :
  ${MODULES_ORDRE[*]}
EOF
}

# ---------- configuration (variables d'environnement ou options) ----------
API="${API:-http://localhost:5139}"
ETAB_ID="${ETAB_ID:-}"
ADMIN_USER="${ADMIN_USER:-admin}"
ADMIN_MDP="${ADMIN_MDP:-MotDePasseSolide123!}"
MDP_DEMO="${MDP_DEMO:-MotDePasseSolide123!}"
CLE_AMORCAGE="${CLE_AMORCAGE:-cle-amorcage-developpement-uniquement}"
CLE_DASH_APPAREILS="${CLE_DASH_APPAREILS:-cle-dashboard-appareils-developpement-uniquement}"
VOLUME="${VOLUME:-standard}"
GRAINE="${GRAINE:-2026}"
NOUVELLE_ECOLE=""
SEULEMENT=""
SANS=""
OUI=0
DISTANT=0
RAPPORT="${RAPPORT:-}"   # vide = nom choisi à la fin (école + éventuel suffixe -partiel)

while [ $# -gt 0 ]; do
  case "$1" in
    --creer-ecole) NOUVELLE_ECOLE="${2:-}"; shift ;;
    --etablissement) ETAB_ID="${2:-}"; shift ;;
    --utilisateur) ADMIN_USER="${2:-}"; shift ;;
    --mot-de-passe) ADMIN_MDP="${2:-}"; shift ;;
    --mdp-demo) MDP_DEMO="${2:-}"; shift ;;
    --api) API="${2:-}"; shift ;;
    --volume) VOLUME="${2:-}"; shift ;;
    --seulement) SEULEMENT="${2:-}"; shift ;;
    --sans) SANS="${2:-}"; shift ;;
    --graine) GRAINE="${2:-}"; shift ;;
    --cle-amorcage) CLE_AMORCAGE="${2:-}"; shift ;;
    --rapport) RAPPORT="${2:-}"; shift ;;
    --oui) OUI=1 ;;
    --autoriser-distant) DISTANT=1 ;;
    --aide|-h|--help) usage; exit 0 ;;
    *) echo "Option inconnue : $1 (voir --aide)" >&2; exit 2 ;;
  esac
  shift
done

# ---------- prérequis ----------
for outil in curl jq md5sum date; do
  command -v "$outil" >/dev/null 2>&1 || { echo "Outil requis introuvable : $outil" >&2; exit 2; }
done
case "$VOLUME" in
  rapide)   NB_ENSEIGNANTS=14; NB_ELEVES=70;  NB_CLASSES_MAX=1; JOURS_PRESENCE=6;  NB_DEPENSES=14; NB_CLASSES_PRESENCE=4 ;;
  standard) NB_ENSEIGNANTS=30; NB_ELEVES=200; NB_CLASSES_MAX=2; JOURS_PRESENCE=10; NB_DEPENSES=26; NB_CLASSES_PRESENCE=6 ;;
  complet)  NB_ENSEIGNANTS=50; NB_ELEVES=400; NB_CLASSES_MAX=3; JOURS_PRESENCE=15; NB_DEPENSES=40; NB_CLASSES_PRESENCE=10 ;;
  *) echo "--volume doit valoir rapide, standard ou complet (reçu : $VOLUME)" >&2; exit 2 ;;
esac
if [ -z "$NOUVELLE_ECOLE" ] && [ -z "$ETAB_ID" ]; then
  echo "Précise la cible : --creer-ecole \"Nom\"  ou  --etablissement GUID  (voir --aide)." >&2
  exit 2
fi
if [ -n "$ETAB_ID" ] && ! [[ "$ETAB_ID" =~ ^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$ ]]; then
  echo "--etablissement n'est pas un GUID valide : $ETAB_ID" >&2; exit 2
fi
# Garde-fou : ce script écrit des milliers de lignes. Jamais sur une Api distante par accident.
if [[ ! "$API" =~ ^https?://(localhost|127\.0\.0\.1|\[::1\])(:|/|$) ]] && [ "$DISTANT" = 0 ]; then
  echo "REFUS : $API n'est pas une Api locale. Ajoute --autoriser-distant si c'est voulu." >&2
  exit 2
fi

# shellcheck source=/dev/null
source "$DIR/seed-demo/lib.sh"
source "$DIR/seed-demo/donnees.sh"
source "$DIR/seed-demo/contexte.sh"
for f in "$DIR"/seed-demo/m[0-9][0-9]-*.sh; do source "$f"; done
source "$DIR/seed-demo/rapport.sh"

TMP=$(mktemp -d)
trap 'rm -rf "$TMP"' EXIT

# Niveaux retenus selon le volume.
case "$VOLUME" in
  rapide)   NIVEAUX_RETENUS=("${NIVEAUX_RAPIDE[@]}") ;;
  standard) NIVEAUX_RETENUS=("${NIVEAUX_STANDARD[@]}") ;;
  *)        NIVEAUX_RETENUS=(); for l in "${NIVEAUX_CATALOGUE[@]}"; do NIVEAUX_RETENUS+=("${l%%|*}"); done ;;
esac

# ---------- accès à l'Api ----------
printf '%sGénieSchool — données de démonstration%s\n' "$C_B" "$C_0"
printf 'Api : %s   volume : %s   graine : %s\n' "$API" "$VOLUME" "$GRAINE"
code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 15 "$API/swagger/v1/swagger.json" 2>/dev/null || true)
if [ "$code" != 200 ]; then
  echo "L'Api ne répond pas sur $API (HTTP ${code:-000}). Lance-la :  cd src/GenieSoft.Api && dotnet run" >&2
  echo "Et vérifie que PostgreSQL tourne :  docker ps --filter name=geniesoft-postgres-dev" >&2
  exit 2
fi

# ---------- école ----------
if [ -n "$NOUVELLE_ECOLE" ]; then
  reponse=$(curl -sS --max-time 60 -X POST "$API/api/amorcage/etablissement" \
    -H 'Content-Type: application/json' -H "X-Cle-Amorcage: $CLE_AMORCAGE" \
    -d "$(jq -n --arg n "$NOUVELLE_ECOLE" --arg u "$ADMIN_USER" --arg p "$ADMIN_MDP" \
          '{codePays:"NE",nomEtablissement:$n,secteur:0,nomUtilisateurAdmin:$u,motDePasseAdmin:$p,nomCompletAdmin:"Directeur de démonstration"}')" 2>&1)
  ETAB_ID=$(jq -r '.etablissementId // empty' <<<"$reponse" 2>/dev/null)
  if [ -z "$ETAB_ID" ]; then
    echo "Création de l'école impossible : $reponse" >&2
    echo "(clé d'amorçage fausse, mot de passe de moins de 12 caractères, ou limite de 5 créations / 10 min)" >&2
    exit 2
  fi
  echo "École créée : $ETAB_ID"
fi

if ! connecter; then
  echo "Connexion impossible (utilisateur '$ADMIN_USER', établissement $ETAB_ID)." >&2
  echo "Vérifie --utilisateur / --mot-de-passe. Les comptes se verrouillent après plusieurs échecs." >&2
  exit 2
fi
NOM_ECOLE=$(lecture /api/etablissement | jq -r '.nom // "?"')
printf 'Établissement : %s (%s)\n' "$NOM_ECOLE" "$ETAB_ID"

if [ "$OUI" = 0 ] && [ -t 0 ]; then
  printf 'Écrire des données de démonstration dans « %s » ? [o/N] ' "$NOM_ECOLE"
  read -r rep
  case "$rep" in o|O|oui|OUI|y|Y) ;; *) echo "Abandon."; exit 0 ;; esac
fi

# ---------- exécution ----------
DEBUT_GLOBAL=$SECONDS
numero=0
for m in "${MODULES_ORDRE[@]}"; do
  numero=$((numero + 1))
  lancer_module "$numero" "$m" "module_${m//-/_}"
done

# ---------- rapport ----------
afficher_resume
# Un fichier par école ; une relance partielle (--seulement / --sans) écrit dans un fichier à part
# pour ne jamais remplacer le plan complet par un plan réduit à quelques modules.
if [ -z "$RAPPORT" ]; then
  RAPPORT="$DIR/seed-demo/sortie/plan-de-test-${ETAB_ID:0:8}"
  [ -n "$SEULEMENT$SANS" ] && RAPPORT+="-partiel"
  RAPPORT+=".md"
fi
ecrire_plan_de_test "$RAPPORT"
printf '\nPlan de test généré : %s\n' "$RAPPORT"
total_echecs=0
for l in "${RAPPORT_MODULES[@]}"; do IFS='|' read -r _ _ _ e _ <<<"$l"; total_echecs=$((total_echecs + e)); done
[ "$total_echecs" -gt 0 ] && exit 1
exit 0
