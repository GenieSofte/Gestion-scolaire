#!/usr/bin/env bash
# Peuple la base locale avec un volume important de données de démonstration,
# via les endpoints Api réels (aucune écriture SQL directe, aucun fichier de
# code applicatif touché) — pour pouvoir juger TOUS les écrans câblés
# (Élèves, Classes, Enseignants, Matières, Emploi du temps, Stages, Notes &
# bulletins, Présences, Finances, Documents élève, Examens nationaux,
# Statistiques, Tableau de bord, Utilisateurs) avec pagination, tri, filtres
# et défilement réels, plutôt que sur une base vide. Statistiques et Tableau
# de bord n'ont pas de section dédiée : ils recalculent tout en direct à
# partir des autres modules déjà peuplés ci-dessous (Élèves/Classes/
# Inscriptions/Sessions d'examen/Présences/Finances).
#
# Prérequis : PostgreSQL + Api déjà lancés, un établissement déjà amorcé
# (voir COLLABORATEUR-DEMARRAGE.md section 2). Un index unique
# (EtablissementId, Code) existe désormais côté Api sur les statuts élèves
# (RAPPORT.md §39.2) : les statuts de référence sont créés de façon
# idempotente ci-dessous (statut_id_ou_creer), relancer ce script ne les
# duplique plus. Pour le reste des données de volume (élèves, classes...),
# relancer ce script ajoute simplement plus de données, sans erreur — SAUF
# les tables à réservation nominative (utilisateurs, ex. "admin",
# "secretaire1") : un second lancement échouera sur ces lignes-là (409), le
# reste continue.
#
# Ordre de grandeur d'un lancement complet : 2 années scolaires, ~42
# élèves→classes, 50 enseignants, 400 élèves, ~406 inscriptions, ~180
# affectations, ~350 créneaux EDT, ~540 évaluations + leurs notes en lot,
# bulletins générés pour chaque classe notée × 3 périodes (+ publication du
# 1er trimestre), 250 échéanciers + paiements, 2 sessions d'examen, ~300
# stages, 2000 documents élève (5 types × 400 élèves). Plusieurs milliers
# d'appels Api séquentiels : compter 10 à 15 minutes.
#
# 2026-10-05 : met aussi en place 3 scénarios précis pour vérifier les
# correctifs client de la séance "Gestion des stages" (voir le résumé
# affiché en fin de script pour les identifiants exacts) :
#   - §48 : quelques élèves ont une inscription pro sur CHACUNE des deux
#     années scolaires créées — vérifie que "Nouveau stage" déduit la classe
#     de l'année la plus récente, jamais une inscription arbitraire.
#   - §49 : voir scripts/exemple-import-eleves.csv (colonne Classe de
#     "Importer des élèves", y compris une classe volontairement inexistante
#     pour vérifier l'avertissement non bloquant).
#   - §50 : le tuteur pédagogique du premier stage créé est désactivé juste
#     après coup — vérifie que "Modifier" ce stage le réaffiche labellisé
#     "(inactif — tuteur actuel)" au lieu de le faire disparaître.
#
# Usage: ./scripts/seed-demo-data.sh [etablissementId]
# Si etablissementId est omis, utilise celui du poste de développement de
# référence (voir COLLABORATEUR-DEMARRAGE.md).

set -euo pipefail

API="http://localhost:5139"
ETAB_ID="${1:-d2cf44cf-cf81-4055-9f66-ff4f27d450e6}"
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

put_silencieux() {
  # put_silencieux <path> <json-body> -> ignore le corps de réponse (204 attendu)
  curl -s -o /dev/null -X PUT "$API$1" \
    -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d "$2"
}

post_silencieux() {
  # post_silencieux <path> [json-body] -> ignore le corps de réponse (204/200 attendu,
  # pas de garde d'échec : utilisé pour les transitions d'état non bloquantes)
  if [ $# -ge 2 ]; then
    curl -s -o /dev/null -X POST "$API$1" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d "$2"
  else
    curl -s -o /dev/null -X POST "$API$1" -H "Authorization: Bearer $TOKEN"
  fi
}

rand_of() {
  # rand_of "a b c" -> un élément au hasard (séparés par espace)
  local arr=($1)
  echo "${arr[$((RANDOM % ${#arr[@]}))]}"
}

statut_id_ou_creer() {
  # statut_id_ou_creer <code> <libelle> <compteCommeActif:true|false> ->
  # affiche l'id existant (relecture de STATUTS_EXISTANTS, capturé une seule
  # fois avant le premier appel) ou crée le statut s'il n'existe pas encore
  # — idempotent, contrairement à un simple post_id systématique : relancer
  # ce script ne duplique plus "Actif"/"Transféré"/"Diplômé"/"Abandonné"
  # (bug réel rencontré le 2026-10-01, RAPPORT.md §39.2/§39.9).
  local code="$1" libelle="$2" compte="$3" id
  id=$(echo "$STATUTS_EXISTANTS" | jq -r --arg c "$code" '[.[] | select(.code == $c)][0].id // empty')
  if [[ "$id" =~ $GUID_RE ]]; then
    echo "$id"
  else
    post_id /api/statuts-eleves "{\"code\":\"$code\",\"libelle\":\"$libelle\",\"compteCommeActif\":$compte}"
  fi
}

date_decalee() {
  # date_decalee <+N|-N jours> -> horodatage Iso8601 Utc à minuit, N jours par rapport à aujourd'hui
  local n="$1"
  date -u -d "$n days" +%Y-%m-%dT00:00:00Z 2>/dev/null || date -u -v"${n}"d +%Y-%m-%dT00:00:00Z
}

echo "== Statuts élèves =="
STATUTS_EXISTANTS=$(curl -s "$API/api/statuts-eleves" -H "Authorization: Bearer $TOKEN")
STATUT_ACTIF=$(statut_id_ou_creer "ACTIF" "Actif" true)
STATUT_TRANSFERE=$(statut_id_ou_creer "TRANSFERE" "Transféré" false)
STATUT_DIPLOME=$(statut_id_ou_creer "DIPLOME" "Diplômé" false)
STATUT_ABANDON=$(statut_id_ou_creer "ABANDON" "Abandonné" false)
echo "  Actif=$STATUT_ACTIF Transféré=$STATUT_TRANSFERE Diplômé=$STATUT_DIPLOME Abandonné=$STATUT_ABANDON"

echo "== Statuts enseignants =="
# Idempotent comme statut_id_ou_creer ci-dessus (même défaut réel constaté
# ici le 2026-10-05 : un 2e lancement sans garde abandonnait TOUT le script
# dès cette section, avant même Classes/Élèves/Stages, "Cette ressource
# existe déjà" n'étant pas un GUID pour post_id).
STATUTS_ENS_EXISTANTS=$(curl -s "$API/api/statuts-enseignants" -H "Authorization: Bearer $TOKEN")
statut_enseignant_id_ou_creer() {
  local code="$1" libelle="$2" id
  id=$(echo "$STATUTS_ENS_EXISTANTS" | jq -r --arg c "$code" '[.[] | select(.code == $c)][0].id // empty')
  if [[ "$id" =~ $GUID_RE ]]; then
    echo "$id"
  else
    post_id /api/statuts-enseignants "{\"code\":\"$code\",\"libelle\":\"$libelle\"}"
  fi
}
STATUT_ENS_ACTIF=$(statut_enseignant_id_ou_creer "ACTIF" "Actif")
STATUT_ENS_CONGE=$(statut_enseignant_id_ou_creer "CONGE" "En congé")
echo "  Actif=$STATUT_ENS_ACTIF Congé=$STATUT_ENS_CONGE"

echo "== Années scolaires (2, pour tester la résolution multi-années des stages — RAPPORT.md §48) =="
# Idempotent (RAPPORT §214) : relancer le script recréait ces deux années à chaque fois, d'où des « 2026-2027 » en double.
ANNEES_EXISTANTES=$(curl -s "$API/api/annees-scolaires" -H "Authorization: Bearer $TOKEN")
annee_id_ou_creer() {
  local libelle="$1" corps="$2" id
  id=$(echo "$ANNEES_EXISTANTES" | jq -r --arg l "$libelle" '[.[] | select(.libelle == $l)][0].id // empty')
  if [[ "$id" =~ $GUID_RE ]]; then
    echo "$id"
  else
    post_id /api/annees-scolaires "$corps"
  fi
}
ANNEE_ID=$(annee_id_ou_creer "2026-2027" '{"libelle":"2026-2027","dateDebut":"2026-10-01T00:00:00Z","dateFin":"2027-06-30T00:00:00Z"}')
ANNEE_PRECEDENTE_ID=$(annee_id_ou_creer "2025-2026" '{"libelle":"2025-2026","dateDebut":"2025-10-01T00:00:00Z","dateFin":"2026-06-30T00:00:00Z"}')
echo "  2026-2027 (courante)=$ANNEE_ID"
echo "  2025-2026 (précédente)=$ANNEE_PRECEDENTE_ID"

echo "== Niveaux de classes + Classes (générales) =="
# Enums sérialisés en numérique par l'Api (System.Text.Json sans
# JsonStringEnumConverter) : Cycle{Primaire=0,College=1,Lycee=2},
# TypeEnseignement{General=0,Professionnel=1}.
declare -a CLASSE_IDS
declare -a CLASSE_IDS_3EME
declare -a CLASSE_IDS_TERMINALE
cycle_code() {
  case "$1" in
    Primaire) echo 0 ;;
    College) echo 1 ;;
    Lycee) echo 2 ;;
  esac
}
creer_niveau_et_classes() {
  local nom="$1" cycle="$2" nb="$3" type_examen="${4:-}"
  local cycle_num niveau_id corps_niveau
  cycle_num=$(cycle_code "$cycle")
  corps_niveau="{\"nom\":\"$nom\",\"cycle\":$cycle_num}"
  # TypeExamen{Bepc=0,Baccalaureat=1,...} — associe le niveau à l'examen
  # national qu'il prépare (RAPPORT.md §59) : depuis ce chantier,
  # CreerSessionExamenHandler refuse toute classe dont le niveau n'est pas
  # associé au type d'examen de la session (sinon "n'est pas associée à
  # l'examen …"), donc "3ème"/"Terminale" doivent porter cette association
  # pour que la section "Sessions d'examen" plus bas puisse encore créer les
  # sessions BEPC/Baccalauréat.
  [ -n "$type_examen" ] && corps_niveau="{\"nom\":\"$nom\",\"cycle\":$cycle_num,\"typeExamenAssocie\":$type_examen}"
  niveau_id=$(post_id /api/niveaux-classes "$corps_niveau")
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

avant=${#CLASSE_IDS[@]}
creer_niveau_et_classes "3ème" College 2 0   # 0 = TypeExamen.Bepc
CLASSE_IDS_3EME=("${CLASSE_IDS[@]:$avant}")

creer_niveau_et_classes "2nde" Lycee 2
creer_niveau_et_classes "1ère" Lycee 2

avant=${#CLASSE_IDS[@]}
creer_niveau_et_classes "Terminale" Lycee 2 1   # 1 = TypeExamen.Baccalaureat
CLASSE_IDS_TERMINALE=("${CLASSE_IDS[@]:$avant}")

echo "  Total classes générales créées: ${#CLASSE_IDS[@]}"

echo "== Niveaux de classes + Classes (filière professionnelle, Bac Pro) =="
declare -a CLASSE_IDS_PRO
creer_niveau_et_classes_pro() {
  local nom="$1" cycle="$2" nb="$3"
  local cycle_num niveau_id
  cycle_num=$(cycle_code "$cycle")
  niveau_id=$(post_id /api/niveaux-classes "{\"nom\":\"$nom\",\"cycle\":$cycle_num}")
  local lettres=(A B C D E)
  for ((i = 0; i < nb; i++)); do
    local lettre="${lettres[$i]}"
    local capacite=$((20 + RANDOM % 15))
    local cid
    cid=$(post_id /api/classes "{\"nom\":\"$nom$lettre\",\"niveauClasseId\":\"$niveau_id\",\"anneeScolaireId\":\"$ANNEE_ID\",\"cycle\":$cycle_num,\"typeEnseignement\":1,\"capacite\":$capacite}")
    CLASSE_IDS+=("$cid")
    CLASSE_IDS_PRO+=("$cid")
  done
  echo "  $nom ($cycle, Professionnel): $nb classe(s)"
}
creer_niveau_et_classes_pro "CAP Électricité" Lycee 2
CLASSE_CAP_ELEC_A_ID="${CLASSE_IDS_PRO[$((${#CLASSE_IDS_PRO[@]} - 2))]}"   # lettre A, année courante
creer_niveau_et_classes_pro "CAP Mécanique Auto" Lycee 2
creer_niveau_et_classes_pro "Bac Pro Commerce" Lycee 2
creer_niveau_et_classes_pro "Bac Pro Industriel" Lycee 2
CLASSE_BAC_INDUS_A_ID="${CLASSE_IDS_PRO[$((${#CLASSE_IDS_PRO[@]} - 2))]}"  # lettre A, année courante
echo "  Total classes (générales + pro): ${#CLASSE_IDS[@]}"

echo "== Classes pro de l'année PRÉCÉDENTE (2 classes, même niveaux — pour le scénario multi-années) =="
# Un même niveau ("CAP Électricité", "Bac Pro Industriel") existe les deux
# années ; seule la classe (Classe.AnneeScolaireId) diffère. Sert uniquement
# à fabriquer, ci-dessous, un élève avec deux inscriptions pro sur deux
# années différentes — le cas exact que résout StageViewModel.ChargerAsync
# (RAPPORT.md §48, g.First() non déterministe corrigé vers l'année la plus
# récente).
NIVEAU_CAP_ELEC_ID=$(post_id /api/niveaux-classes '{"nom":"CAP Électricité (préc.)","cycle":2}')
NIVEAU_BAC_INDUS_ID=$(post_id /api/niveaux-classes '{"nom":"Bac Pro Industriel (préc.)","cycle":2}')
CLASSE_PRO_PRECEDENTE_1=$(post_id /api/classes "{\"nom\":\"CAP ÉlectricitéA (2025-2026)\",\"niveauClasseId\":\"$NIVEAU_CAP_ELEC_ID\",\"anneeScolaireId\":\"$ANNEE_PRECEDENTE_ID\",\"cycle\":2,\"typeEnseignement\":1,\"capacite\":25}")
CLASSE_PRO_PRECEDENTE_2=$(post_id /api/classes "{\"nom\":\"Bac Pro IndustrielA (2025-2026)\",\"niveauClasseId\":\"$NIVEAU_BAC_INDUS_ID\",\"anneeScolaireId\":\"$ANNEE_PRECEDENTE_ID\",\"cycle\":2,\"typeEnseignement\":1,\"capacite\":25}")
echo "  2 classes pro créées pour 2025-2026."

echo "== Types de filières + Filières (léger, écran Paramètres) =="
TF_GEN=$(post_id /api/types-filieres '{"code":"GEN","nom":"Générale"}')
TF_PRO=$(post_id /api/types-filieres '{"code":"PRO","nom":"Professionnelle"}')
post_id /api/filieres "{\"nom\":\"Sciences Économiques et Sociales\",\"typeFiliereId\":\"$TF_GEN\"}" >/dev/null
post_id /api/filieres "{\"nom\":\"Sciences Expérimentales\",\"typeFiliereId\":\"$TF_GEN\"}" >/dev/null
post_id /api/filieres "{\"nom\":\"Électrotechnique\",\"typeFiliereId\":\"$TF_PRO\"}" >/dev/null
post_id /api/filieres "{\"nom\":\"Comptabilité-Gestion\",\"typeFiliereId\":\"$TF_PRO\"}" >/dev/null
echo "  2 types de filières, 4 filières."

echo "== Matières =="
MATIERES_NOMS=("Mathématiques" "Français" "Anglais" "Sciences de la Vie et de la Terre" \
  "Physique-Chimie" "Histoire-Géographie" "Éducation Civique" \
  "Éducation Physique et Sportive" "Arabe" "Informatique" "Arts Plastiques" \
  "Musique" "Philosophie" "Économie" "Hausa")
declare -a MATIERE_IDS
for m in "${MATIERES_NOMS[@]}"; do
  mid=$(post_id /api/matieres "{\"nom\":\"$m\"}")
  MATIERE_IDS+=("$mid")
done
echo "  ${#MATIERES_NOMS[@]} matières créées."

echo "== Enseignants (50) =="
PRENOMS_H="Ibrahim Moussa Abdoulaye Souleymane Boubacar Issoufou Amadou Oumarou Rabiou Garba Yahaya Adamou"
PRENOMS_F="Aissata Fatima Hadiza Zeinabou Aminata Rakia Halima Mariama Salamatou Ramatou Balkissa Zara"
NOMS="Issoufou Moutari Abdou Sani Harouna Boureima Yacouba Tahirou Chaibou Adamou Illiassou Maiga Souley Idrissa Alkassoum Garba Ousmane Boubacar"
declare -a ENSEIGNANT_IDS
for i in $(seq 1 50); do
  if ((RANDOM % 2 == 0)); then
    prenom=$(rand_of "$PRENOMS_H"); sexe="M"
  else
    prenom=$(rand_of "$PRENOMS_F"); sexe="F"
  fi
  nom=$(rand_of "$NOMS")
  statut=$([ $((RANDOM % 5)) -lt 4 ] && echo "$STATUT_ENS_ACTIF" || echo "$STATUT_ENS_CONGE")
  ens_id=$(post_id /api/enseignants "{\"prenom\":\"$prenom\",\"nom\":\"$nom $i\",\"statutEnseignantId\":\"$statut\",\"codeEnseignant\":\"ENS-$(printf '%03d' "$i")\",\"sexe\":\"$sexe\"}")
  ENSEIGNANT_IDS+=("$ens_id")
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

echo "== Inscriptions (élèves → classes, condition pour tout le reste) =="
declare -A INSCRITS_PAR_CLASSE   # classeId -> "eleveId eleveId ..." (espaces)
TYPES_INSCRIPTION=(0 0 0 1 2)    # TypeInscription{Nouvelle=0,Reinscription=1,Transfert=2}, pondéré vers Nouvelle
for i in "${!ELEVE_IDS[@]}"; do
  eid="${ELEVE_IDS[$i]}"
  cid="${CLASSE_IDS[$((RANDOM % ${#CLASSE_IDS[@]}))]}"
  type_insc="${TYPES_INSCRIPTION[$((RANDOM % ${#TYPES_INSCRIPTION[@]}))]}"
  post_id /api/inscriptions "{\"eleveId\":\"$eid\",\"anneeScolaireId\":\"$ANNEE_ID\",\"classeId\":\"$cid\",\"typeInscription\":$type_insc}" >/dev/null
  INSCRITS_PAR_CLASSE[$cid]+="$eid "
  (( (i+1) % 50 == 0 )) && echo "  ...$((i+1)) inscriptions"
done
echo "  400 inscriptions créées."

echo "== Inscriptions historiques multi-années (scénario RAPPORT.md §48) =="
# Prend jusqu'à 3 élèves déjà inscrits cette année dans "CAP ÉlectricitéA" ou
# "Bac Pro IndustrielA" et leur ajoute UNE SECONDE inscription, sur l'année
# PRÉCÉDENTE, dans la classe pro équivalente de 2025-2026 — exactement le cas
# qu'il faut pour vérifier dans "Nouveau stage" que la classe déduite est
# bien celle de l'année la plus récente, jamais une inscription arbitraire.
nb_historiques=0
for cid_courante in "$CLASSE_CAP_ELEC_A_ID" "$CLASSE_BAC_INDUS_A_ID"; do
  cid_precedente="$CLASSE_PRO_PRECEDENTE_1"
  [ "$cid_courante" = "$CLASSE_BAC_INDUS_A_ID" ] && cid_precedente="$CLASSE_PRO_PRECEDENTE_2"
  eleves_classe="${INSCRITS_PAR_CLASSE[$cid_courante]:-}"
  n=0
  for eid in $eleves_classe; do
    ((n >= 3)) && break
    post_id /api/inscriptions "{\"eleveId\":\"$eid\",\"anneeScolaireId\":\"$ANNEE_PRECEDENTE_ID\",\"classeId\":\"$cid_precedente\",\"typeInscription\":1}" >/dev/null
    n=$((n + 1))
    nb_historiques=$((nb_historiques + 1))
  done
done
echo "  $nb_historiques inscriptions historiques créées (élèves avec 2 années)."

echo "== Présences (500) =="
# StatutPresence{Present=0,Absent=1,Retard=2} — pondéré vers Present.
STATUTS_PRESENCE=(0 0 0 0 1 2)
for i in $(seq 1 500); do
  eid="${ELEVE_IDS[$((RANDOM % ${#ELEVE_IDS[@]}))]}"
  cid="${CLASSE_IDS[$((RANDOM % ${#CLASSE_IDS[@]}))]}"
  jours_avant=$((RANDOM % 30))
  date=$(date_decalee "-$jours_avant")
  statut="${STATUTS_PRESENCE[$((RANDOM % ${#STATUTS_PRESENCE[@]}))]}"
  post_id /api/presences "{\"eleveId\":\"$eid\",\"classeId\":\"$cid\",\"date\":\"$date\",\"statut\":$statut}" >/dev/null
  ((i % 100 == 0)) && echo "  ...$i présences"
done
echo "  500 présences créées."

echo "== Affectations enseignants (classe × matière, ~5/classe) =="
declare -A PROF_PRINCIPAL_DEFINI
declare -A AFFECTATIONS_PAR_CLASSE   # classeId -> "matiereId:enseignantId matiereId:enseignantId ..."
NB_MATIERES_PAR_CLASSE=5
matieres_alea() {
  # matieres_alea <n> -> imprime n identifiants distincts de MATIERE_IDS, séparés par espace
  local n="$1" total=${#MATIERE_IDS[@]}
  local idx=()
  while [ "${#idx[@]}" -lt "$n" ] && [ "${#idx[@]}" -lt "$total" ]; do
    local pick=$((RANDOM % total))
    if [[ ! " ${idx[*]} " == *" $pick "* ]]; then
      idx+=("$pick")
    fi
  done
  local out=()
  for i in "${idx[@]}"; do out+=("${MATIERE_IDS[$i]}"); done
  echo "${out[@]}"
}
for cid in "${CLASSE_IDS[@]}"; do
  read -ra matieres_classe <<< "$(matieres_alea "$NB_MATIERES_PAR_CLASSE")"
  for mid in "${matieres_classe[@]}"; do
    ensid="${ENSEIGNANT_IDS[$((RANDOM % ${#ENSEIGNANT_IDS[@]}))]}"
    coeff=$((1 + RANDOM % 4))
    heures=$((1 + RANDOM % 5))
    principal="false"
    if [ -z "${PROF_PRINCIPAL_DEFINI[$cid]:-}" ]; then
      principal="true"
      PROF_PRINCIPAL_DEFINI[$cid]=1
    fi
    post_id /api/affectations-enseignants "{\"enseignantId\":\"$ensid\",\"classeId\":\"$cid\",\"matiereId\":\"$mid\",\"anneeScolaireId\":\"$ANNEE_ID\",\"coefficient\":$coeff,\"heuresParSemaine\":$heures,\"professeurPrincipal\":$principal}" >/dev/null
    AFFECTATIONS_PAR_CLASSE[$cid]+="$mid:$ensid "
  done
done
echo "  Affectations créées pour ${#CLASSE_IDS[@]} classes (~$NB_MATIERES_PAR_CLASSE matières/classe)."

echo "== Créneaux d'emploi du temps (2/affectation, sans conflit classe ni enseignant) =="
JOURS=(1 2 3 4 5)
SLOTS=("08:00:00-09:00:00" "09:00:00-10:00:00" "10:15:00-11:15:00" "11:15:00-12:15:00" "14:00:00-15:00:00" "15:00:00-16:00:00")
declare -A CLASSE_OCCUPE   # "classeId|jour|slotIdx" -> 1
declare -A PROF_OCCUPE     # "ensId|jour|slotIdx" -> 1
NB_CRENEAUX_PAR_AFFECTATION=2
nb_creneaux=0
for cid in "${CLASSE_IDS[@]}"; do
  affectations="${AFFECTATIONS_PAR_CLASSE[$cid]:-}"
  for paire in $affectations; do
    mid="${paire%%:*}"
    ensid="${paire##*:}"
    place=0
    for ((essai = 0; essai < 15 && place < NB_CRENEAUX_PAR_AFFECTATION; essai++)); do
      jour="${JOURS[$((RANDOM % ${#JOURS[@]}))]}"
      slotidx=$((RANDOM % ${#SLOTS[@]}))
      cle_classe="$cid|$jour|$slotidx"
      cle_prof="$ensid|$jour|$slotidx"
      if [ -z "${CLASSE_OCCUPE[$cle_classe]:-}" ] && [ -z "${PROF_OCCUPE[$cle_prof]:-}" ]; then
        CLASSE_OCCUPE[$cle_classe]=1
        PROF_OCCUPE[$cle_prof]=1
        plage="${SLOTS[$slotidx]}"
        heure_debut="${plage%-*}"
        heure_fin="${plage#*-}"
        post_id /api/creneaux-edt "{\"classeId\":\"$cid\",\"matiereId\":\"$mid\",\"enseignantId\":\"$ensid\",\"anneeScolaireId\":\"$ANNEE_ID\",\"jourSemaine\":$jour,\"heureDebut\":\"$heure_debut\",\"heureFin\":\"$heure_fin\",\"salle\":\"Salle $((1 + RANDOM % 20))\"}" >/dev/null
        place=$((place + 1))
        nb_creneaux=$((nb_creneaux + 1))
      fi
    done
  done
done
echo "  $nb_creneaux créneaux créés."

echo "== Périodes de notation, types d'évaluation, barème =="
PERIODE1_ID=$(post_id /api/periodes-notation "{\"anneeScolaireId\":\"$ANNEE_ID\",\"nom\":\"1er trimestre\",\"dateDebut\":\"2026-10-01T00:00:00Z\",\"dateFin\":\"2026-12-20T00:00:00Z\"}")
PERIODE2_ID=$(post_id /api/periodes-notation "{\"anneeScolaireId\":\"$ANNEE_ID\",\"nom\":\"2e trimestre\",\"dateDebut\":\"2027-01-05T00:00:00Z\",\"dateFin\":\"2027-03-20T00:00:00Z\"}")
PERIODE3_ID=$(post_id /api/periodes-notation "{\"anneeScolaireId\":\"$ANNEE_ID\",\"nom\":\"3e trimestre\",\"dateDebut\":\"2027-04-01T00:00:00Z\",\"dateFin\":\"2027-06-30T00:00:00Z\"}")
PERIODE_IDS=("$PERIODE1_ID" "$PERIODE2_ID" "$PERIODE3_ID")
PERIODE_DATES=("2026-11-15T00:00:00Z" "2027-02-15T00:00:00Z" "2027-05-15T00:00:00Z")

TYPE_EVAL_CC=$(post_id /api/types-evaluation '{"code":"CC","libelle":"Contrôle continu"}')
TYPE_EVAL_EXA=$(post_id /api/types-evaluation '{"code":"EXA","libelle":"Examen"}')
TYPE_EVAL_COMP=$(post_id /api/types-evaluation '{"code":"COMP","libelle":"Composition"}')
TYPES_EVAL_IDS=("$TYPE_EVAL_CC" "$TYPE_EVAL_EXA" "$TYPE_EVAL_COMP")

post_id /api/baremes-notation '{"noteMaximale":20}' >/dev/null
echo "  3 périodes, 3 types d'évaluation, 1 barème /20."

echo "== Évaluations + notes en lot + soumission/validation (peut prendre plusieurs minutes) =="
nb_evals=0
nb_classes_traitees=0
for cid in "${CLASSE_IDS[@]}"; do
  affectations="${AFFECTATIONS_PAR_CLASSE[$cid]:-}"
  eleves_classe="${INSCRITS_PAR_CLASSE[$cid]:-}"
  nb_classes_traitees=$((nb_classes_traitees + 1))
  if [ -z "$eleves_classe" ] || [ -z "$affectations" ]; then
    continue
  fi
  for paire in $affectations; do
    mid="${paire%%:*}"
    ensid="${paire##*:}"
    for p in 0 1 2; do
      periode_id="${PERIODE_IDS[$p]}"
      date_eval="${PERIODE_DATES[$p]}"
      type_eval="${TYPES_EVAL_IDS[$((RANDOM % 3))]}"
      coeff=$((1 + RANDOM % 3))
      eval_id=$(post_id /api/evaluations "{\"periodeId\":\"$periode_id\",\"classeId\":\"$cid\",\"matiereId\":\"$mid\",\"enseignantId\":\"$ensid\",\"typeEvaluationId\":\"$type_eval\",\"nom\":\"Devoir\",\"dateEvaluation\":\"$date_eval\",\"noteMaximale\":20,\"coefficient\":$coeff}")
      nb_evals=$((nb_evals + 1))

      items=()
      for eid in $eleves_classe; do
        if ((RANDOM % 15 == 0)); then
          items+=("{\"evaluationId\":\"$eval_id\",\"eleveId\":\"$eid\",\"valeur\":null,\"absent\":true}")
        else
          valeur=$((4 + RANDOM % 15))
          items+=("{\"evaluationId\":\"$eval_id\",\"eleveId\":\"$eid\",\"valeur\":$valeur,\"absent\":false}")
        fi
      done
      body="{\"notes\":[$(IFS=,; echo "${items[*]}")]}"
      post_silencieux /api/notes/lot "$body"
      post_silencieux "/api/evaluations/$eval_id/soumettre"
      post_silencieux "/api/evaluations/$eval_id/valider"
    done
  done
  (( nb_classes_traitees % 5 == 0 )) && echo "  ...$nb_classes_traitees classes traitées, $nb_evals évaluations jusqu'ici"
done
echo "  $nb_evals évaluations créées, notées (en lot) et validées."

echo "== Synthèses de période + Bulletins (3 périodes, toutes les classes notées) =="
# GenererBulletinsHandler exige des synthèses de période déjà générées (sinon
# ErreurValidationException "Générez-les d'abord") — on les génère donc
# d'abord pour chaque classe×période, avant d'appeler /api/bulletins/generer.
# Seules les classes ayant reçu des évaluations ci-dessus (même garde que la
# boucle précédente : élèves ET affectations) ont des notes à synthétiser.
nb_classes_bulletins=0
for cid in "${CLASSE_IDS[@]}"; do
  affectations="${AFFECTATIONS_PAR_CLASSE[$cid]:-}"
  eleves_classe="${INSCRITS_PAR_CLASSE[$cid]:-}"
  if [ -z "$eleves_classe" ] || [ -z "$affectations" ]; then
    continue
  fi
  nb_classes_bulletins=$((nb_classes_bulletins + 1))
  for periode_id in "${PERIODE_IDS[@]}"; do
    post_silencieux /api/syntheses-periode/generer "{\"classeId\":\"$cid\",\"periodeId\":\"$periode_id\"}"
    post_silencieux /api/bulletins/generer "{\"classeId\":\"$cid\",\"periodeId\":\"$periode_id\"}"
  done
  (( nb_classes_bulletins % 5 == 0 )) && echo "  ...$nb_classes_bulletins classes (synthèses + bulletins générés)"
done
echo "  Synthèses + bulletins générés pour $nb_classes_bulletins classes × 3 périodes."

echo "== Publication des bulletins du 1er trimestre (~80%, le reste reste \"Généré\" pour tester Publier) =="
nb_publies=0
nb_bulletins_t1=0
for id in $(curl -s "$API/api/bulletins?periodeId=$PERIODE1_ID" -H "Authorization: Bearer $TOKEN" | jq -r '.[].id'); do
  nb_bulletins_t1=$((nb_bulletins_t1 + 1))
  if ((RANDOM % 10 < 8)); then
    decision="Admis en classe supérieure"
    ((RANDOM % 4 == 0)) && decision="Passage conditionnel"
    post_silencieux "/api/bulletins/$id/publier" "{\"commentaireDirection\":\"Ensemble satisfaisant, poursuivre les efforts.\",\"decision\":\"$decision\"}"
    nb_publies=$((nb_publies + 1))
  fi
done
echo "  $nb_publies/$nb_bulletins_t1 bulletin(s) du 1er trimestre publiés (2e/3e trimestre laissés \"Généré\")."

echo "== Finances : types de frais, périodes, modes de paiement, grille tarifaire =="
TF_SCOL=$(post_id /api/types-frais '{"nom":"Scolarité","code":"SCOL","obligatoire":true,"recurrent":true,"montantDefaut":null}')
TF_CANT=$(post_id /api/types-frais '{"nom":"Cantine","code":"CANT","obligatoire":false,"recurrent":true,"montantDefaut":null}')
TF_TRANS=$(post_id /api/types-frais '{"nom":"Transport","code":"TRANSP","obligatoire":false,"recurrent":true,"montantDefaut":null}')
TF_EXAM=$(post_id /api/types-frais "{\"nom\":\"Frais d'examen\",\"code\":\"EXAM\",\"obligatoire\":false,\"recurrent\":false,\"montantDefaut\":null}")
TYPES_FRAIS_IDS=("$TF_SCOL" "$TF_CANT" "$TF_TRANS" "$TF_EXAM")

PF1=$(post_id /api/periodes-frais '{"code":"T1","libelle":"1er trimestre"}')
PF2=$(post_id /api/periodes-frais '{"code":"T2","libelle":"2e trimestre"}')
PF3=$(post_id /api/periodes-frais '{"code":"T3","libelle":"3e trimestre"}')
PERIODES_FRAIS_IDS=("$PF1" "$PF2" "$PF3")

MP_ESP=$(post_id /api/modes-paiement '{"code":"ESPECES","libelle":"Espèces"}')
MP_VIR=$(post_id /api/modes-paiement '{"code":"VIREMENT","libelle":"Virement bancaire"}')
MP_MOB=$(post_id /api/modes-paiement '{"code":"MOBILE","libelle":"Mobile Money"}')
MODES_PAIEMENT_IDS=("$MP_ESP" "$MP_VIR" "$MP_MOB")

nb_grilles=0
for tf in "${TYPES_FRAIS_IDS[@]}"; do
  for pf in "${PERIODES_FRAIS_IDS[@]}"; do
    montant=$(( (5000 + RANDOM % 20) * 1000 ))
    post_id /api/grilles-tarifaires "{\"typeFraisId\":\"$tf\",\"periodeFraisId\":\"$pf\",\"secteur\":0,\"typeEnseignement\":0,\"montant\":$montant}" >/dev/null
    montant2=$(( (4000 + RANDOM % 15) * 1000 ))
    post_id /api/grilles-tarifaires "{\"typeFraisId\":\"$tf\",\"periodeFraisId\":\"$pf\",\"secteur\":0,\"typeEnseignement\":1,\"montant\":$montant2}" >/dev/null
    nb_grilles=$((nb_grilles + 2))
  done
done
echo "  4 types de frais, 3 périodes, 3 modes de paiement, $nb_grilles lignes de grille tarifaire."

echo "== Échéanciers + paiements (250 premiers élèves) =="
nb_echeanciers=0
nb_paiements=0
recu_compteur=1
for i in "${!ELEVE_IDS[@]}"; do
  ((i >= 250)) && break
  eid="${ELEVE_IDS[$i]}"
  montant_total=$(( (60 + RANDOM % 40) * 1000 ))
  echeance=$(date_decalee "+90")
  ech_id=$(post_id /api/echeanciers "{\"eleveId\":\"$eid\",\"typeFraisId\":\"$TF_SCOL\",\"periodeFraisId\":\"$PF1\",\"montantTotal\":$montant_total,\"echeance\":\"$echeance\"}")
  nb_echeanciers=$((nb_echeanciers + 1))
  if ((RANDOM % 10 < 7)); then
    montant_paye=$(( montant_total * (40 + RANDOM % 61) / 100 ))
    mode="${MODES_PAIEMENT_IDS[$((RANDOM % 3))]}"
    date_paiement=$(date_decalee "-$((RANDOM % 60))")
    # Suffixe $RANDOM (même garde que numeroMatricule plus haut) : numeroRecu
    # est unique en base, "REC-00001" seul collisionnait dès le 2e lancement
    # (2026-10-05, constaté).
    numero_recu="REC-$(printf '%05d' "$recu_compteur")-$RANDOM"
    post_id /api/paiements "{\"eleveId\":\"$eid\",\"echeancierId\":\"$ech_id\",\"montant\":$montant_paye,\"datePaiement\":\"$date_paiement\",\"modePaiementId\":\"$mode\",\"referenceTransaction\":null,\"numeroRecu\":\"$numero_recu\",\"motifRecu\":\"Scolarité 1er trimestre\"}" >/dev/null
    nb_paiements=$((nb_paiements + 1))
    recu_compteur=$((recu_compteur + 1))
  fi
  (( (i+1) % 50 == 0 )) && echo "  ...$((i+1)) échéanciers"
done
echo "  $nb_echeanciers échéanciers créés, $nb_paiements paiements enregistrés."

echo "== Sessions d'examen (BEPC sur les 3ème, Baccalauréat sur les Terminale) =="
json_liste_classes() {
  local ids=("$@")
  local out="["
  local premier=1
  for id in "${ids[@]}"; do
    [ "$premier" -eq 0 ] && out+=","
    out+="\"$id\""
    premier=0
  done
  out+="]"
  echo "$out"
}
SESSION_BEPC_ID=$(post_id /api/sessions-examen "{\"type\":0,\"anneeScolaireId\":\"$ANNEE_ID\",\"classeIds\":$(json_liste_classes "${CLASSE_IDS_3EME[@]}")}")
SESSION_BAC_ID=$(post_id /api/sessions-examen "{\"type\":1,\"anneeScolaireId\":\"$ANNEE_ID\",\"classeIds\":$(json_liste_classes "${CLASSE_IDS_TERMINALE[@]}")}")
echo "  2 sessions d'examen créées (BEPC, Baccalauréat)."

traiter_session_examen() {
  local session_id="$1" libelle="$2"
  post_silencieux "/api/sessions-examen/$session_id/exporter"
  post_silencieux "/api/sessions-examen/$session_id/convoquer"
  local candidats n=0 resultat
  candidats=$(curl -s "$API/api/sessions-examen/$session_id/candidats" -H "Authorization: Bearer $TOKEN" | jq -r '.[].id')
  for cand_id in $candidats; do
    resultat=$([ $((RANDOM % 10)) -lt 8 ] && echo 1 || echo 2)   # ResultatExamen{EnAttente=0,Admis=1,Ajourne=2}
    post_silencieux "/api/sessions-examen/$session_id/candidats/$cand_id/resultat" "{\"resultat\":$resultat}"
    n=$((n + 1))
  done
  echo "  $libelle : $n candidats convoqués, résultats enregistrés."
}
traiter_session_examen "$SESSION_BEPC_ID" "BEPC"
traiter_session_examen "$SESSION_BAC_ID" "Baccalauréat"

echo "== Utilisateurs additionnels =="
# post_id abandonnerait tout le script (set -e) au 2e lancement, ces logins
# étant réservés nominativement (409 déjà vu) — remplacé ici par un essai
# tolérant : un échec sur CETTE section précise n'empêche jamais d'atteindre
# "Stages" plus bas (contrairement à avant ce correctif, malgré ce que
# prétendait le commentaire de tête).
NOMS_UTIL=("secretaire1:Aïcha Moussa" "censeur1:Boubacar Sani" "comptable1:Hadiza Idrissa" "surveillant1:Yahaya Garba" "surveillant2:Rakia Adamou" "econome1:Souleymane Oumarou")
nb_util_crees=0
for entree in "${NOMS_UTIL[@]}"; do
  login="${entree%%:*}"
  nom_complet="${entree##*:}"
  resp=$(post /api/utilisateurs "{\"nomUtilisateur\":\"$login\",\"motDePasse\":\"MotDePasseSolide123!\",\"nomComplet\":\"$nom_complet\"}")
  if [[ "$(echo "$resp" | tr -d '"')" =~ $GUID_RE ]]; then
    nb_util_crees=$((nb_util_crees + 1))
  else
    echo "  (ignoré, probablement déjà existant : $login)"
  fi
done
echo "  $nb_util_crees/${#NOMS_UTIL[@]} utilisateurs supplémentaires créés."

echo "== Stages (élèves de filière professionnelle, ~80% des inscrits) =="
ENTREPRISES=("SORAZ" "NIGELEC" "Sonitel" "Orange Niger" "Total Énergies Niger" "Bank Of Africa" "Ecobank Niger" "Brigade Niger BTP" "Garage Moderne" "Menuiserie Alpha" "Boulangerie Awa" "Hôtel Gaweye" "Imprimerie du Sahel" "Ciments du Sahel")
THEMES=("Maintenance électrique industrielle" "Comptabilité générale" "Gestion de la relation client" "Maintenance des véhicules" "Réseaux informatiques" "Vente et négociation commerciale" "Gestion de stock" "Sécurité au travail")
nb_stages=0
for cid in "${CLASSE_IDS_PRO[@]}"; do
  eleves_classe="${INSCRITS_PAR_CLASSE[$cid]:-}"
  [ -z "$eleves_classe" ] && continue
  for eid in $eleves_classe; do
    ((RANDOM % 5 == 0)) && continue   # ~80% des élèves de filière pro ont un stage
    entreprise=$(rand_of "$(printf '%s ' "${ENTREPRISES[@]}")")
    theme=$(rand_of "$(printf '%s ' "${THEMES[@]}")")
    tuteur="${ENSEIGNANT_IDS[$((RANDOM % ${#ENSEIGNANT_IDS[@]}))]}"
    nom_maitre="$(rand_of "$PRENOMS_H") $(rand_of "$NOMS")"
    tel_maitre="+227 9$((RANDOM % 9))$((RANDOM % 9))$((RANDOM % 9))$((RANDOM % 9))$((RANDOM % 9))$((RANDOM % 9))$((RANDOM % 9))"

    profil=$((RANDOM % 4))
    case $profil in
      0) debut=$(date_decalee "+10"); fin=$(date_decalee "+40") ;;   # à venir
      1) debut=$(date_decalee "-10"); fin=$(date_decalee "+20") ;;   # en cours
      2) debut=$(date_decalee "-60"); fin=$(date_decalee "-20") ;;   # terminé, sans note
      3) debut=$(date_decalee "-90"); fin=$(date_decalee "-30") ;;   # terminé, évalué
    esac

    sid=$(post_id /api/stages "{\"eleveId\":\"$eid\",\"classeId\":\"$cid\",\"anneeScolaireId\":\"$ANNEE_ID\",\"nomEntreprise\":\"$entreprise\",\"adresseEntreprise\":\"Niamey\",\"themeStage\":\"$theme\",\"enseignantTuteurId\":\"$tuteur\",\"nomMaitreStage\":\"$nom_maitre\",\"telephoneMaitreStage\":\"$tel_maitre\",\"emailMaitreStage\":null,\"dateDebut\":\"$debut\",\"dateFin\":\"$fin\"}")
    nb_stages=$((nb_stages + 1))
    [ -z "${TUTEUR_PREMIER_STAGE:-}" ] && TUTEUR_PREMIER_STAGE="$tuteur"

    if [ "$profil" -eq 3 ]; then
      note=$((RANDOM % 16 + 5))
      put_silencieux "/api/stages/$sid" "{\"nomEntreprise\":\"$entreprise\",\"adresseEntreprise\":\"Niamey\",\"themeStage\":\"$theme\",\"enseignantTuteurId\":\"$tuteur\",\"nomMaitreStage\":\"$nom_maitre\",\"telephoneMaitreStage\":\"$tel_maitre\",\"emailMaitreStage\":null,\"dateDebut\":\"$debut\",\"dateFin\":\"$fin\",\"noteFinale\":$note,\"appreciation\":\"Stage très satisfaisant, bonne intégration dans l'entreprise.\"}"
    fi
  done
done
echo "  $nb_stages stages créés."

echo "== Tuteur désactivé après-coup (scénario RAPPORT.md §50) =="
# Désactive le tuteur du tout premier stage créé ci-dessus : en ouvrant
# "Modifier" sur ce stage précis dans le client, le tuteur doit réapparaître
# libellé "(inactif — tuteur actuel)" et rester présélectionné, au lieu de
# disparaître silencieusement du ComboBox.
if [ -n "${TUTEUR_PREMIER_STAGE:-}" ]; then
  put_silencieux "/api/enseignants/$TUTEUR_PREMIER_STAGE/statut" '{"actif":false}'
  echo "  Tuteur $TUTEUR_PREMIER_STAGE désactivé — ouvrez \"Modifier\" sur son premier stage pour vérifier le §50."
fi

echo "== Types de document (5) =="
TD_NAISSANCE=$(post_id /api/types-document '{"nom":"Acte de naissance","obligatoire":true}')
TD_MEDICAL=$(post_id /api/types-document '{"nom":"Certificat médical","obligatoire":true}')
TD_PHOTO=$(post_id /api/types-document "{\"nom\":\"Photo d'identité\",\"obligatoire\":true}")
TD_SCOLARITE=$(post_id /api/types-document '{"nom":"Certificat de scolarité précédente","obligatoire":false}')
TD_CASIER=$(post_id /api/types-document '{"nom":"Extrait de casier judiciaire","obligatoire":false}')
TYPES_DOCUMENT_IDS=("$TD_NAISSANCE" "$TD_MEDICAL" "$TD_PHOTO" "$TD_SCOLARITE" "$TD_CASIER")
NOMS_FICHIERS_DOCUMENT=("acte-naissance" "certificat-medical" "photo-identite" "certificat-scolarite" "extrait-casier")
echo "  5 types de document créés."

echo "== Documents élève (5 types × 400 élèves, ~82% fournis) =="
nb_documents=0
nb_documents_fournis=0
for i in "${!ELEVE_IDS[@]}"; do
  eid="${ELEVE_IDS[$i]}"
  for ti in "${!TYPES_DOCUMENT_IDS[@]}"; do
    td="${TYPES_DOCUMENT_IDS[$ti]}"
    if ((RANDOM % 100 < 82)); then
      chemin="documents/eleve-$((i + 1))/${NOMS_FICHIERS_DOCUMENT[$ti]}.pdf"
      post_id /api/documents-eleve "{\"eleveId\":\"$eid\",\"typeDocumentId\":\"$td\",\"fourni\":true,\"cheminFichier\":\"$chemin\"}" >/dev/null
      nb_documents_fournis=$((nb_documents_fournis + 1))
    else
      post_id /api/documents-eleve "{\"eleveId\":\"$eid\",\"typeDocumentId\":\"$td\",\"fourni\":false,\"cheminFichier\":null}" >/dev/null
    fi
    nb_documents=$((nb_documents + 1))
  done
  (( (i + 1) % 50 == 0 )) && echo "  ...$((i + 1)) élèves ($nb_documents documents)"
done
echo "  $nb_documents documents créés ($nb_documents_fournis fournis)."

echo ""
echo "== Terminé =="
echo "Années scolaires:  $(curl -s "$API/api/annees-scolaires" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Élèves:            $(curl -s "$API/api/eleves" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Classes:           $(curl -s "$API/api/classes" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Enseignants:       $(curl -s "$API/api/enseignants" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Matières:          $(curl -s "$API/api/matieres" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Inscriptions:      $(curl -s "$API/api/inscriptions" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Présences:         $(curl -s "$API/api/presences" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Affectations:      $(curl -s "$API/api/affectations-enseignants" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Créneaux EDT:      $(curl -s "$API/api/creneaux-edt" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Évaluations:       $(curl -s "$API/api/evaluations" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Notes:             $(curl -s "$API/api/notes" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Bulletins:         $nb_classes_bulletins classe(s) × 3 périodes générées, $nb_publies/$nb_bulletins_t1 publiés (1er trimestre)"
echo "Échéanciers:       $(curl -s "$API/api/echeanciers" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Paiements:         $(curl -s "$API/api/paiements" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Sessions d'examen: $(curl -s "$API/api/sessions-examen" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Stages:            $(curl -s "$API/api/stages" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Documents élève:   $(curl -s "$API/api/documents-eleve" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo "Utilisateurs:      $(curl -s "$API/api/utilisateurs" -H "Authorization: Bearer $TOKEN" | jq 'length')"
echo ""
echo "Scénarios de test spécifiques câblés par ce script :"
echo "  - §48 (StageViewModel) : $nb_historiques élève(s) avec une inscription pro sur 2025-2026 ET"
echo "    2026-2027 — ouvrir \"Nouveau stage\" et sélectionner un tel élève doit afficher la classe de"
echo "    2026-2027, jamais celle de 2025-2026."
echo "  - §50 (Modifier un stage) : tuteur $TUTEUR_PREMIER_STAGE désactivé — \"Modifier\" sur son premier"
echo "    stage doit le réafficher libellé \"(inactif — tuteur actuel)\", présélectionné, sans bloquer"
echo "    l'enregistrement."
echo "  - §49 (Importer des élèves) : voir scripts/exemple-import-eleves.csv (colonne Classe,"
echo "    y compris une classe inexistante pour vérifier l'avertissement non bloquant)."
echo ""
echo "Redémarre/reconnecte le client Avalonia pour voir les listes peuplées."
