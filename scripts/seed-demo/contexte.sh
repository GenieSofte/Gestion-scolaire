#!/usr/bin/env bash
# contexte.sh — relecture de l'existant. Avant chaque module, on recharge l'état
# RÉEL de l'établissement depuis l'Api : c'est ce qui rend chaque module autonome
# (--seulement) et le script rejouable (on ne recrée jamais ce qui existe).

# Année scolaire courante : année de rentrée AD, du 1er octobre AD au 30 juin AD+1.
# (Avant septembre, l'année qui s'achève est encore « courante ».)
_mois=$((10#${AUJOURDHUI:5:2}))
if [ "$_mois" -ge 9 ]; then AD=${AUJOURDHUI:0:4}; else AD=$(( ${AUJOURDHUI:0:4} - 1 )); fi
LIB_COURANTE="$AD-$((AD + 1))"
LIB_PRECEDENTE="$((AD - 1))-$AD"
NOMS_PERIODES=("1er trimestre" "2e trimestre" "3e trimestre")
T_COURANT=("$AD-10-01|$AD-12-20" "$((AD + 1))-01-05|$((AD + 1))-03-20" "$((AD + 1))-04-01|$((AD + 1))-06-30")
T_PRECEDENT=("$((AD - 1))-10-01|$((AD - 1))-12-20" "$AD-01-05|$AD-03-20" "$AD-04-01|$AD-06-30")

ANNEE_ID=""; ANNEE_PREC_ID=""
declare -a ELEVE_IDS=() ENS_IDS=() CLASSES_COURANTES=() CLASSES_PRECEDENTES=() PERIODES_COURANTES=() PERIODES_PRECEDENTES=()
declare -A ELEVE_MAT=() ELEVE_ACTIF=() ELEVE_SEXE=() ENS_CODE=() ENS_ACTIF=() CLASSE_NOM=() CLASSE_PRO=() CLASSE_NIVEAU=() CLASSE_PAR_CLE=()
declare -A INSCRIT_CLASSE=() INSCRITS_PAR_CLASSE=() AFFECT_PAR_CLASSE=()

# charger_ref <préfixe> <chemin-liste> <champ-clé> : REF["préfixe:valeur"]=id
charger_ref() {
  local k v
  while IFS=$'\t' read -r k v; do
    [ -n "$k" ] && REF["$1:$k"]="$v"
  done < <(lecture "$2" | jq -r --arg c "$3" '.[]? | select(.[$c] != null) | "\(.[$c])\t\(.id)"' 2>/dev/null)
}

charger_contexte() {
  REF=(); ELEVE_IDS=(); ENS_IDS=(); CLASSES_COURANTES=(); CLASSES_PRECEDENTES=()
  PERIODES_COURANTES=(); PERIODES_PRECEDENTES=()
  ELEVE_MAT=(); ELEVE_ACTIF=(); ELEVE_SEXE=(); ENS_CODE=(); ENS_ACTIF=(); CLASSE_NOM=(); CLASSE_PRO=(); CLASSE_NIVEAU=(); CLASSE_PAR_CLE=()
  INSCRIT_CLASSE=(); INSCRITS_PAR_CLASSE=(); AFFECT_PAR_CLASSE=()
  local id a b c nom

  # Référentiels simples, indexés par leur clé naturelle.
  charger_ref statut_eleve /api/statuts-eleves code
  charger_ref statut_ens /api/statuts-enseignants code
  charger_ref matiere /api/matieres code
  charger_ref niveau /api/niveaux-classes nom
  charger_ref type_frais /api/types-frais code
  charger_ref periode_frais /api/periodes-frais code
  charger_ref mode_paiement /api/modes-paiement code
  charger_ref type_eval /api/types-evaluation code
  charger_ref type_document /api/types-document nom
  charger_ref motif_absence /api/motifs-absence code
  charger_ref type_incident /api/types-incident code
  charger_ref type_sanction /api/types-sanction code
  charger_ref categorie_depense /api/categories-depense nom
  charger_ref type_filiere /api/types-filieres code
  charger_ref filiere /api/filieres nom
  charger_ref annee /api/annees-scolaires libelle
  charger_ref role /api/roles code
  charger_ref gabarit /api/gabarits-bulletin nom
  ANNEE_ID="${REF[annee:$LIB_COURANTE]:-}"
  ANNEE_PREC_ID="${REF[annee:$LIB_PRECEDENTE]:-}"

  # Périodes de notation : REF["periode:<annéeId>:<nom>"].
  while IFS=$'\t' read -r id a nom; do REF["periode:$a:$nom"]="$id"; done \
    < <(lecture /api/periodes-notation | jq -r '.[]? | [.id,.anneeScolaireId,.nom]|@tsv' 2>/dev/null)
  for nom in "${NOMS_PERIODES[@]}"; do
    PERIODES_COURANTES+=("${REF[periode:$ANNEE_ID:$nom]:-}")
    PERIODES_PRECEDENTES+=("${REF[periode:$ANNEE_PREC_ID:$nom]:-}")
  done

  # Classes (triées par nom, pour un ordre stable d'un lancement à l'autre).
  while IFS=$'\t' read -r id nom a b c; do
    CLASSE_NOM[$id]="$nom"; CLASSE_PRO[$id]="$b"; CLASSE_NIVEAU[$id]="$c"; CLASSE_PAR_CLE["$a|$nom"]="$id"
    if [ "$a" = "$ANNEE_ID" ]; then CLASSES_COURANTES+=("$id")
    elif [ "$a" = "$ANNEE_PREC_ID" ]; then CLASSES_PRECEDENTES+=("$id"); fi
  done < <(lecture /api/classes | jq -r '[.[]? | select(.estSupprime != true)] | sort_by(.nom)[] | [.id,.nom,.anneeScolaireId,(.typeEnseignement==1),.niveauClasseId]|@tsv' 2>/dev/null)

  # Élèves de la démonstration (matricule DEMO-xxxx) et enseignants (code ENS-xxx).
  while IFS=$'\t' read -r id nom a b; do
    ELEVE_IDS+=("$id"); ELEVE_MAT[$id]="$nom"; ELEVE_ACTIF[$id]="$a"; ELEVE_SEXE[$id]="$b"
  done < <(lecture /api/eleves | jq -r '[.[]? | select((.numeroMatricule // "") | startswith("DEMO-"))] | sort_by(.numeroMatricule)[] | [.id,.numeroMatricule,.actif,.sexe]|@tsv' 2>/dev/null)
  while IFS=$'\t' read -r id nom a; do
    ENS_IDS+=("$id"); ENS_CODE[$id]="$nom"; ENS_ACTIF[$id]="$a"
  done < <(lecture /api/enseignants | jq -r '[.[]? | select((.codeEnseignant // "") | startswith("ENS-"))] | sort_by(.codeEnseignant)[] | [.id,.codeEnseignant,.actif]|@tsv' 2>/dev/null)

  # Inscriptions et affectations. Indexées par CLASSE : chaque classe appartient à une
  # seule année, donc les classes de l'année précédente y figurent aussi, sans conflit.
  while IFS=$'\t' read -r id a b; do
    INSCRIT_CLASSE["$id|$a"]="$b"
    INSCRITS_PAR_CLASSE[$b]+="$id "
  done < <(lecture /api/inscriptions | jq -r '.[]? | [.eleveId,.anneeScolaireId,.classeId]|@tsv' 2>/dev/null)
  while IFS=$'\t' read -r id a b c; do
    AFFECT_PAR_CLASSE[$a]+="$b:$id "
  done < <(lecture /api/affectations-enseignants | jq -r '.[]? | [.enseignantId,.classeId,.matiereId,.anneeScolaireId]|@tsv' 2>/dev/null)
}
