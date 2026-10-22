#!/usr/bin/env bash
# m11-notes.sh — évaluations et notes.
#
#  ANNÉE PRÉCÉDENTE (classes de l'historique) : 3 trimestres complets, évaluations toutes
#  VALIDÉES (verrouillées) → de quoi générer et publier des bulletins archivés.
#
#  ANNÉE COURANTE, 1er trimestre (en cours) : 2 évaluations par matière, aux ÉTATS variés
#  pour tester le cycle de vie complet :
#     « Devoir 1 »  toujours VALIDÉE (verrouillée) ;
#     « Devoir 2 »  VALIDÉE 40 %, SOUMISE (à valider) 30 %, BROUILLON avec saisie partielle 30 %.
#  Les 2e et 3e trimestres n'ont aucune évaluation (ils n'ont pas commencé).
#
# Les notes comprennent des absents (comptés 0) et des élèves « non notés ».

ajouter_jours() { date -u -d "$1 $2 days" +%Y-%m-%d; }          # ajouter_jours AAAA-MM-JJ N
date_min() { [[ "$1" < "$2" ]] && printf '%s' "$1" || printf '%s' "$2"; }
date_max() { [[ "$1" > "$2" ]] && printf '%s' "$1" || printf '%s' "$2"; }

# notes_json <évaluationId> <élèves...> -> JSON du lot ; $NOTES_TAUX_SAISIE = % d'élèves notés
notes_json() {
  local ev="$1" taux="$2"; shift 2
  local eid items="" val
  for eid in "$@"; do
    alea 100
    if [ "$R" -ge "$taux" ]; then continue; fi                                  # non noté (saisie partielle)
    alea 100
    if [ "$R" -lt 6 ]; then
      items+="${items:+,}{\"evaluationId\":\"$ev\",\"eleveId\":\"$eid\",\"valeur\":null,\"absent\":true}"
    else
      alea 36; val="$((R / 2 + 2)).$((R % 2 * 5))"                              # de 2,0 à 19,5 par demi-point
      items+="${items:+,}{\"evaluationId\":\"$ev\",\"eleveId\":\"$eid\",\"valeur\":$val,\"absent\":false}"
    fi
  done
  printf '{"notes":[%s]}' "$items"
}

# creer_evaluation <classe> <matiere> <enseignant> <période> <nom> <typeCode> <date> <coef> <taux de saisie> <état: valide|soumise|brouillon> <élèves...>
creer_evaluation() {
  local cid="$1" mid="$2" ens="$3" per="$4" nom="$5" tcode="$6" date="$7" coef="$8" taux="$9" etat="${10}"; shift 10
  local clef="$cid|$mid|$per|$nom" evid
  if [ -n "${EVAL_EXISTE[$clef]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); return 0; fi
  creer "évaluation $nom" /api/evaluations "$(jq -nc --arg p "$per" --arg c "$cid" --arg m "$mid" --arg e "$ens" --arg t "${REF[type_eval:$tcode]:-}" \
      --arg n "$nom" --arg d "$(iso "$date")" --argjson co "$coef" '{periodeId:$p,classeId:$c,matiereId:$m,enseignantId:$e,typeEvaluationId:$t,nom:$n,dateEvaluation:$d,noteMaximale:20,coefficient:$co}')" || return 1
  evid="$ID"; EVAL_EXISTE["$clef"]="$evid"
  [ "$#" -gt 0 ] && action "notes en lot de $nom" POST /api/notes/lot "$(notes_json "$evid" "$taux" "$@")" >/dev/null
  case "$etat" in
    valide)  action "soumission de $nom" POST "/api/evaluations/$evid/soumettre" >/dev/null && action "validation de $nom" POST "/api/evaluations/$evid/valider" >/dev/null && NB_VALIDEES=$((NB_VALIDEES + 1)) ;;
    soumise) action "soumission de $nom" POST "/api/evaluations/$evid/soumettre" >/dev/null && NB_SOUMISES=$((NB_SOUMISES + 1)) ;;
    *)       NB_BROUILLONS=$((NB_BROUILLONS + 1)) ;;
  esac
}

module_notes() {
  if [ "${#CLASSES_COURANTES[@]}" -eq 0 ] || [ "${#ELEVE_IDS[@]}" -eq 0 ]; then
    echo "    ✗ il faut des classes, des élèves inscrits et des affectations : lance d'abord les modules précédents" >&2
    MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  declare -gA EVAL_EXISTE=()
  NB_VALIDEES=0; NB_SOUMISES=0; NB_BROUILLONS=0
  local k a
  while IFS=$'\t' read -r k a; do EVAL_EXISTE["$k"]="$a"; done \
    < <(lecture /api/evaluations | jq -r '.[]? | ["\(.classeId)|\(.matiereId)|\(.periodeId)|\(.nom)", .id] | @tsv' 2>/dev/null)

  local cid pair mid ens annee eleves p deb fin dmax d1 d2 coef etat2 nb_classes=0
  local aujourdhui="$AUJOURDHUI"
  for cid in "${CLASSES_COURANTES[@]}" "${CLASSES_PRECEDENTES[@]}"; do
    eleves="${INSCRITS_PAR_CLASSE[$cid]:-}"; [ -z "$eleves" ] && continue
    [ -z "${AFFECT_PAR_CLASSE[$cid]:-}" ] && continue
    nb_classes=$((nb_classes + 1))
    if [[ " ${CLASSES_COURANTES[*]} " == *" $cid "* ]]; then annee=courante; else annee=precedente; fi
    for pair in ${AFFECT_PAR_CLASSE[$cid]}; do
      mid="${pair%%:*}"; ens="${pair##*:}"
      if [ "$annee" = precedente ]; then
        for p in 0 1 2; do
          IFS='|' read -r deb fin <<<"${T_PRECEDENT[$p]}"
          alea 3; coef=$((R + 1))
          creer_evaluation "$cid" "$mid" "$ens" "${PERIODES_PRECEDENTES[$p]}" "Devoir 1" DEV "$(ajouter_jours "$deb" 10)" "$coef" 100 valide $eleves
          creer_evaluation "$cid" "$mid" "$ens" "${PERIODES_PRECEDENTES[$p]}" "Composition" COMP "$(ajouter_jours "$deb" 55)" 3 100 valide $eleves
        done
      else
        IFS='|' read -r deb fin <<<"${T_COURANT[0]}"
        [[ "$aujourdhui" < "$deb" ]] && continue                                   # le trimestre n'a pas commencé
        dmax=$(date_min "$fin" "$aujourdhui")
        d1=$(date_max "$deb" "$(ajouter_jours "$dmax" -14)"); d2=$(date_max "$deb" "$(ajouter_jours "$dmax" -3)")
        alea 3; coef=$((R + 1))
        creer_evaluation "$cid" "$mid" "$ens" "${PERIODES_COURANTES[0]}" "Devoir 1" DEV "$d1" "$coef" 100 valide $eleves
        alea 100; if [ "$R" -lt 40 ]; then etat2=valide; elif [ "$R" -lt 70 ]; then etat2=soumise; else etat2=brouillon; fi
        if [ "$etat2" = brouillon ]; then
          creer_evaluation "$cid" "$mid" "$ens" "${PERIODES_COURANTES[0]}" "Devoir 2" DEV "$d2" 1 55 brouillon $eleves
        else
          creer_evaluation "$cid" "$mid" "$ens" "${PERIODES_COURANTES[0]}" "Devoir 2" DEV "$d2" 1 100 "$etat2" $eleves
        fi
      fi
    done
    progres "$nb_classes" "$(( ${#CLASSES_COURANTES[@]} + ${#CLASSES_PRECEDENTES[@]} ))" "classes notées"
  done
  sous_etape "évaluations : ${NB_VALIDEES} verrouillées, ${NB_SOUMISES} à valider, ${NB_BROUILLONS} brouillons"

  plan "Notes & bulletins" "Notes & bulletins › Saisie des notes" "Choisir une classe, une matière, le 1er trimestre : « Devoir 1 » VERROUILLÉE ; « Devoir 2 » selon la matière : Verrouillée, À valider ou Brouillon (saisie partielle, notes manquantes). Tester la saisie, les absents (comptés 0), « Non noté », l'enregistrement."
  plan "Notes & bulletins" "Notes & bulletins › Verrouiller / Valider" "Sur une évaluation « À valider » ou « Brouillon » : récapitulatif puis verrouillage ; reprise après échec. Historique d'une note et d'une évaluation."
  plan "Notes & bulletins" "Notes & bulletins › Vue d'ensemble" "Moyenne PROVISOIRE (toutes évaluations) et moyenne OFFICIELLE (verrouillées seulement) différentes là où il reste des brouillons."
  plan "Notes & bulletins" "Année $LIB_PRECEDENTE" "Classes de l'année précédente : 3 trimestres, toutes évaluations verrouillées (consultation et bulletins archivés)."
}
