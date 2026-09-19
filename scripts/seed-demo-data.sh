#!/usr/bin/env bash
# Peuple la base locale avec un volume important de données de démonstration,
# via les endpoints Api réels (aucune écriture SQL directe, aucun fichier de
# code applicatif touché) — pour pouvoir juger les écrans câblés (Élèves,
# Classes, Enseignants, Matières, Présences) avec pagination, tri, défilement
# réels, plutôt que sur une base vide.
#
# Prérequis : PostgreSQL + Api déjà lancés, un établissement déjà amorcé
# (voir COLLABORATEUR-DEMARRAGE.md section 2). Aucune contrainte d'unicité
# n'existe sur les codes de référence (statuts, etc.) côté Api : relancer ce
# script plusieurs fois ajoute simplement plus de données, sans erreur.
#
# Usage: ./scripts/seed-demo-data.sh [etablissementId]
# Si etablissementId est omis, utilise celui amorcé lors de la mise en route
# initiale documentée dans COLLABORATEUR-DEMARRAGE.md.

set -euo pipefail

API="http://localhost:5139"
ETAB_ID="${1:-69465132-0aaa-48c4-bd92-ae06a41a37db}"
NOM_UTILISATEUR="admin"
MOT_DE_PASSE="MotDePasseSolide123!"

GUID_RE='^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$'

echo "== Connexion à l'Api ($API) =="
TOKEN=$(curl -s -X POST "$API/api/auth/login" \
  -H "Content-Type: application/json" \
  -d "{\"nomUtilisateur\":\"$NOM_UTILISATEUR\",\"motDePasse\":\"$MOT_DE_PASSE\",\"etablissementId\":\"$ETAB_ID\"}" \
  | jq -r '.token // empty')

if [ -z "$TOKEN" ]; then
  echo "ÉCHEC de connexion. Vérifie que l'Api tourne (curl $API/swagger) et que" >&2
  echo "l'établissement/l'admin existent (etablissementId=$ETAB_ID)." >&2
  exit 1
fi
echo "Connecté."

post() {
  # post <path> <json-body>  ->  affiche le corps brut de la réponse
  curl -s -X POST "$API$1" \
    -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
    -d "$2"
}

post_id() {
  # post_id <path> <json-body>  ->  affiche l'id créé (guid), échoue sinon
  local resp id
  resp=$(post "$1" "$2")
  id=$(echo "$resp" | tr -d '"')
  if ! [[ "$id" =~ $GUID_RE ]]; then
    echo "ÉCHEC sur POST $1 avec body: $2" >&2
    echo "Réponse reçue: $resp" >&2
    exit 1
  fi
  echo "$id"
}

rand_of() {
  # rand_of "a b c" -> un élément au hasard (séparés par espace)
  local arr=($1)
  echo "${arr[$((RANDOM % ${#arr[@]}))]}"
}

echo "== Statuts élèves =="
STATUT_ACTIF=$(post_id /api/statuts-eleves '{"code":"ACTIF","libelle":"Actif"}')
STATUT_TRANSFERE=$(post_id /api/statuts-eleves '{"code":"TRANSFERE","libelle":"Transféré"}')
STATUT_DIPLOME=$(post_id /api/statuts-eleves '{"code":"DIPLOME","libelle":"Diplômé"}')
echo "  Actif=$STATUT_ACTIF Transféré=$STATUT_TRANSFERE Diplômé=$STATUT_DIPLOME"

echo "== Statuts enseignants =="
STATUT_ENS_ACTIF=$(post_id /api/statuts-enseignants '{"code":"ACTIF","libelle":"Actif"}')
STATUT_ENS_CONGE=$(post_id /api/statuts-enseignants '{"code":"CONGE","libelle":"En congé"}')
echo "  Actif=$STATUT_ENS_ACTIF Congé=$STATUT_ENS_CONGE"

echo "== Année scolaire =="
ANNEE_ID=$(post_id /api/annees-scolaires '{"libelle":"2026-2027","dateDebut":"2026-10-01T00:00:00Z","dateFin":"2027-06-30T00:00:00Z"}')
echo "  2026-2027=$ANNEE_ID"

echo "== Niveaux de classes + Classes =="
# Enums sérialisés en numérique par l'Api (System.Text.Json sans
# JsonStringEnumConverter) : Cycle{Primaire=0,College=1,Lycee=2},
# TypeEnseignement{General=0,Professionnel=1}.
declare -a CLASSE_IDS
cycle_code() {
  case "$1" in
    Primaire) echo 0 ;;
    College) echo 1 ;;
    Lycee) echo 2 ;;
  esac
}
creer_niveau_et_classes() {
  local nom="$1" cycle="$2" nb="$3"
  local cycle_num niveau_id
  cycle_num=$(cycle_code "$cycle")
  niveau_id=$(post_id /api/niveaux-classes "{\"nom\":\"$nom\",\"cycle\":$cycle_num}")
  local lettres=(A B C D E)
  for ((i = 0; i < nb; i++)); do
    local lettre="${lettres[$i]}"
    local capacite=$((30 + RANDOM % 20))
    local cid
    cid=$(post_id /api/classes "{\"nom\":\"$nom$lettre\",\"niveauClasseId\":\"$niveau_id\",\"anneeScolaireId\":\"$ANNEE_ID\",\"cycle\":$cycle_num,\"typeEnseignement\":0,\"capacite\":$capacite}")
    CLASSE_IDS+=("$cid")
  done
  echo "  $nom ($cycle): $nb classe(s)"
}
creer_niveau_et_classes "CI" Primaire 2
creer_niveau_et_classes "CP" Primaire 2
creer_niveau_et_classes "CE1" Primaire 2
creer_niveau_et_classes "CE2" Primaire 2
creer_niveau_et_classes "CM1" Primaire 2
creer_niveau_et_classes "CM2" Primaire 2
creer_niveau_et_classes "6ème" College 3
creer_niveau_et_classes "5ème" College 3
creer_niveau_et_classes "4ème" College 2
creer_niveau_et_classes "3ème" College 2
creer_niveau_et_classes "2nde" Lycee 2
creer_niveau_et_classes "1ère" Lycee 2
creer_niveau_et_classes "Terminale" Lycee 2
echo "  Total classes créées: ${#CLASSE_IDS[@]}"

echo "== Matières =="
MATIERES_NOMS=("Mathématiques" "Français" "Anglais" "Sciences de la Vie et de la Terre" \
  "Physique-Chimie" "Histoire-Géographie" "Éducation Civique" \
  "Éducation Physique et Sportive" "Arabe" "Informatique" "Arts Plastiques" \
  "Musique" "Philosophie" "Économie" "Hausa")
for m in "${MATIERES_NOMS[@]}"; do
  post_id /api/matieres "{\"nom\":\"$m\"}" >/dev/null
done
echo "  ${#MATIERES_NOMS[@]} matières créées."

echo "== Enseignants (50) =="
PRENOMS_H="Ibrahim Moussa Abdoulaye Souleymane Boubacar Issoufou Amadou Oumarou Rabiou Garba Yahaya Adamou"
PRENOMS_F="Aissata Fatima Hadiza Zeinabou Aminata Rakia Halima Mariama Salamatou Ramatou Balkissa Zara"
NOMS="Issoufou Moutari Abdou Sani Harouna Boureima Yacouba Tahirou Chaibou Adamou Illiassou Maiga Souley Idrissa Alkassoum Garba Ousmane Boubacar"
for i in $(seq 1 50); do
  if ((RANDOM % 2 == 0)); then
    prenom=$(rand_of "$PRENOMS_H"); sexe="M"
  else
    prenom=$(rand_of "$PRENOMS_F"); sexe="F"
  fi
  nom=$(rand_of "$NOMS")
  statut=$([ $((RANDOM % 5)) -lt 4 ] && echo "$STATUT_ENS_ACTIF" || echo "$STATUT_ENS_CONGE")
  post_id /api/enseignants "{\"prenom\":\"$prenom\",\"nom\":\"$nom $i\",\"statutEnseignantId\":\"$statut\",\"codeEnseignant\":\"ENS-$(printf '%03d' "$i")\",\"sexe\":\"$sexe\"}" >/dev/null
  ((i % 10 == 0)) && echo "  ...$i enseignants"
done
echo "  50 enseignants créés."

echo "== Élèves (400) =="
declare -a ELEVE_IDS
for i in $(seq 1 400); do
  if ((RANDOM % 2 == 0)); then
    prenom=$(rand_of "$PRENOMS_H"); sexe="M"
  else
    prenom=$(rand_of "$PRENOMS_F"); sexe="F"
  fi
  nom=$(rand_of "$NOMS")
  annee=$((2008 + RANDOM % 13))          # 2008-2020 -> âges scolaires réalistes
  mois=$(printf '%02d' $((1 + RANDOM % 12)))
  jour=$(printf '%02d' $((1 + RANDOM % 28)))
  statut=$([ $((RANDOM % 10)) -lt 8 ] && echo "$STATUT_ACTIF" || { [ $((RANDOM % 2)) -eq 0 ] && echo "$STATUT_TRANSFERE" || echo "$STATUT_DIPLOME"; })
  eid=$(post_id /api/eleves "{\"numeroMatricule\":\"MAT-$(printf '%04d' "$i")-$RANDOM\",\"prenom\":\"$prenom\",\"nom\":\"$nom $i\",\"dateNaissance\":\"$annee-$mois-${jour}T00:00:00Z\",\"statutEleveId\":\"$statut\",\"sexe\":\"$sexe\"}")
  ELEVE_IDS+=("$eid")
  ((i % 50 == 0)) && echo "  ...$i élèves"
done
echo "  400 élèves créés."

echo "== Présences (500) =="
# StatutPresence{Present=0,Absent=1,Retard=2} — pondéré vers Present.
STATUTS_PRESENCE=(0 0 0 0 1 2)
for i in $(seq 1 500); do
  eid="${ELEVE_IDS[$((RANDOM % ${#ELEVE_IDS[@]}))]}"
  cid="${CLASSE_IDS[$((RANDOM % ${#CLASSE_IDS[@]}))]}"
  jours_avant=$((RANDOM % 30))
  date=$(date -u -d "-$jours_avant days" +%Y-%m-%dT00:00:00Z 2>/dev/null || date -u -v-"${jours_avant}"d +%Y-%m-%dT00:00:00Z)
  statut="${STATUTS_PRESENCE[$((RANDOM % ${#STATUTS_PRESENCE[@]}))]}"
  post_id /api/presences "{\"eleveId\":\"$eid\",\"classeId\":\"$cid\",\"date\":\"$date\",\"statut\":$statut}" >/dev/null
  ((i % 100 == 0)) && echo "  ...$i présences"
done
echo "  500 présences créées."

echo ""
echo "== Terminé =="
echo "Élèves:      $(curl -s "$API/api/eleves" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Classes:     $(curl -s "$API/api/classes" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Enseignants: $(curl -s "$API/api/enseignants" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Matières:    $(curl -s "$API/api/matieres" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Présences:   $(curl -s "$API/api/presences" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo ""
echo "Redémarre/reconnecte le client Avalonia pour voir les listes peuplées."
