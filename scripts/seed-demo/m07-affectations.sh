#!/usr/bin/env bash
# m07-affectations.sh — affectation d'un enseignant à chaque couple (classe × matière),
# pour l'année courante ET pour les classes de l'année précédente. L'enseignant est
# choisi parmi ceux qui enseignent la matière, le moins chargé d'abord ; les enseignants
# archivés n'en reçoivent plus. Un professeur principal par classe.

niveau_de_classe() {   # niveau_de_classe <classeId> -> nom du niveau (le nom de classe sans sa lettre)
  printf '%s' "${CLASSE_NOM[$1]% *}"
}

matieres_du_niveau() {   # matieres_du_niveau <nom de niveau> -> codes séparés par des espaces
  local l nom c t e mat
  for l in "${NIVEAUX_CATALOGUE[@]}"; do
    IFS='|' read -r nom c t e mat <<<"$l"
    [ "$nom" = "$1" ] && { printf '%s' "$mat"; return; }
  done
}

module_affectations() {
  if [ "${#ENS_IDS[@]}" -eq 0 ] || [ "${#CLASSES_COURANTES[@]}" -eq 0 ]; then
    echo "    ✗ il faut des enseignants et des classes : lance d'abord « enseignants » et « structure »" >&2
    MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  calculer_matieres_utilisees
  local i id code cid annee niveau mid ens coef heures principal pair meilleur charge_min c nb_secours=0 deja pair
  declare -A charge=() candidats=() a_un_principal=()

  # Enseignants actifs, par matière enseignée.
  local actifs=()
  for ((i = 0; i < ${#ENS_IDS[@]}; i++)); do
    id="${ENS_IDS[$i]}"
    [ "${ENS_ACTIF[$id]:-}" = "true" ] || continue
    actifs+=("$i"); charge["$i"]=0
    matieres_de_enseignant "$i"
    candidats["$M1"]+="$i "
    [ "$M2" != "$M1" ] && candidats["$M2"]+="$i "
  done
  # Charge déjà existante (relance du script).
  for cid in "${!AFFECT_PAR_CLASSE[@]}"; do
    for pair in ${AFFECT_PAR_CLASSE[$cid]}; do
      ens="${pair##*:}"
      for ((i = 0; i < ${#ENS_IDS[@]}; i++)); do
        [ "${ENS_IDS[$i]}" = "$ens" ] && charge["$i"]=$(( ${charge["$i"]:-0} + 1 ))
      done
    done
  done

  for cid in "${CLASSES_COURANTES[@]}" "${CLASSES_PRECEDENTES[@]}"; do
    if [[ " ${CLASSES_COURANTES[*]} " == *" $cid "* ]]; then annee="$ANNEE_ID"; else annee="$ANNEE_PREC_ID"; fi
    niveau=$(niveau_de_classe "$cid")
    deja="${AFFECT_PAR_CLASSE[$cid]:-}"
    [ -n "$deja" ] && a_un_principal["$cid"]=1
    for code in $(matieres_du_niveau "$niveau"); do
      mid="${REF[matiere:$code]:-}"
      [ -z "$mid" ] && continue
      if [[ " $deja " == *" $mid:"* ]]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
      # Enseignant le moins chargé parmi ceux qui enseignent cette matière.
      meilleur=""; charge_min=999999
      for c in ${candidats[$code]:-}; do
        if [ "${charge[$c]}" -lt "$charge_min" ]; then charge_min="${charge[$c]}"; meilleur="$c"; fi
      done
      if [ -z "$meilleur" ]; then   # personne n'enseigne cette matière : le moins chargé de tous
        nb_secours=$((nb_secours + 1))
        for c in "${actifs[@]}"; do
          if [ "${charge[$c]}" -lt "$charge_min" ]; then charge_min="${charge[$c]}"; meilleur="$c"; fi
        done
      fi
      [ -z "$meilleur" ] && continue
      ens="${ENS_IDS[$meilleur]}"
      coef="${COEF_MATIERE[$code]:-1}"
      heures=$((coef > 5 ? 5 : coef + 1))
      principal=false
      if [ -z "${a_un_principal[$cid]:-}" ]; then principal=true; a_un_principal["$cid"]=1; fi
      if creer "affectation $code/${CLASSE_NOM[$cid]}" /api/affectations-enseignants \
          "$(jq -nc --arg e "$ens" --arg c "$cid" --arg m "$mid" --arg a "$annee" --argjson co "$coef" --argjson h "$heures" --argjson p "$principal" \
              '{enseignantId:$e,classeId:$c,matiereId:$m,anneeScolaireId:$a,coefficient:$co,heuresParSemaine:$h,professeurPrincipal:$p}')"; then
        charge["$meilleur"]=$(( ${charge[$meilleur]} + 1 ))
      fi
    done
  done
  [ "$nb_secours" -gt 0 ] && sous_etape "(${C_DIM}$nb_secours matière(s) sans titulaire : affectées au moins chargé${C_0})"

  plan "Classes" "Classes › Fiche classe › Enseignants" "Chaque classe a ses matières avec un enseignant, un coefficient et des heures par semaine, et UN professeur principal. Les enseignants archivés (ENS-005, ENS-012) n'ont aucune affectation."
  plan "Enseignants" "Enseignants › Fiche › Classes" "Classes de l'année courante avec effectif réel, matière, charge horaire hebdomadaire totale ; un enseignant peut enseigner la même matière dans plusieurs classes."
}
