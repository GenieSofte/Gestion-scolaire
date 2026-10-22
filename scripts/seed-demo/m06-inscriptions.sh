#!/usr/bin/env bash
# m06-inscriptions.sh — inscription de chaque élève ACTIF dans sa classe de l'année
# courante (condition de presque tout le reste : notes, présences, bulletins, frais),
# et quelques inscriptions sur l'année PRÉCÉDENTE pour le scénario multi-années
# (un élève inscrit deux années de suite, dans deux classes différentes).

module_inscriptions() {
  local nb_cl=${#CLASSES_COURANTES[@]} nb_pr=${#CLASSES_PRECEDENTES[@]}
  if [ "$nb_cl" -eq 0 ] || [ "${#ELEVE_IDS[@]}" -eq 0 ]; then
    echo "    ✗ il faut des classes et des élèves : lance d'abord « structure » et « eleves »" >&2
    MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  local i id cid type pcid niveau nb_actifs=0 nb_hist=0
  for ((i = 0; i < ${#ELEVE_IDS[@]}; i++)); do
    id="${ELEVE_IDS[$i]}"
    alea 10; if [ "$R" -lt 6 ]; then type=0; elif [ "$R" -lt 9 ]; then type=1; else type=2; fi   # nouvelle / réinscription / transfert
    [ $((i % 5)) -eq 0 ] && type=2          # venus d'un autre établissement
    [ "${ELEVE_ACTIF[$id]:-}" = "true" ] || continue     # transférés, abandons, diplômés, exclus : pas d'inscription
    nb_actifs=$((nb_actifs + 1))
    cid="${CLASSES_COURANTES[$((i % nb_cl))]}"
    if [ -n "${INSCRIT_CLASSE["$id|$ANNEE_ID"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
    else
      creer "inscription de ${ELEVE_MAT[$id]}" /api/inscriptions \
        "$(jq -nc --arg e "$id" --arg a "$ANNEE_ID" --arg c "$cid" --argjson t "$type" '{eleveId:$e,anneeScolaireId:$a,classeId:$c,typeInscription:$t}')"
    fi
    # Un élève sur six a AUSSI une inscription l'année précédente, et elle doit être
    # plausible : REDOUBLANT (même niveau l'an dernier) ou PROMU (niveau d'en dessous).
    # Il n'existe des classes de l'année précédente que pour quelques niveaux.
    if [ "$nb_pr" -gt 0 ] && [ $((i % 6)) -eq 1 ] && [ $((i % 5)) -ne 0 ]; then
      niveau="${CLASSE_NOM[$cid]% *}"
      pcid="${CLASSE_PAR_CLE["$ANNEE_PREC_ID|$niveau A"]:-}"                              # redoublant
      [ -z "$pcid" ] && pcid="${CLASSE_PAR_CLE["$ANNEE_PREC_ID|$(niveau_precedent "$niveau") A"]:-}"   # promu
      if [ -z "$pcid" ]; then :
      elif [ -n "${INSCRIT_CLASSE["$id|$ANNEE_PREC_ID"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
      else
        creer "inscription précédente de ${ELEVE_MAT[$id]}" /api/inscriptions \
          "$(jq -nc --arg e "$id" --arg a "$ANNEE_PREC_ID" --arg c "$pcid" '{eleveId:$e,anneeScolaireId:$a,classeId:$c,typeInscription:1}')" && nb_hist=$((nb_hist + 1))
      fi
    fi
    progres $((i + 1)) "${#ELEVE_IDS[@]}" "inscriptions"
  done

  plan "Élèves" "Inscriptions › Nouvelle inscription" "Tous les élèves Actifs sont inscrits ($nb_actifs) ; les types Nouvelle / Réinscription / Transfert sont répartis. Les élèves Transférés, Abandon, Diplômés et Exclus n'ont PAS d'inscription courante."
  plan "Élèves" "Élèves › Fiche › Parcours" "Des élèves REDOUBLANTS ou PROMUS ont une inscription $LIB_PRECEDENTE ET une inscription $LIB_COURANTE (ex. 6ème → 5ème, CAP Électricité redoublant) : la classe affichée doit être celle de l'année la plus récente."
  plan "Classes" "Classes › Fiche classe" "Effectifs réels par classe (aucune classe vide parmi les classes de l'année courante, sauf si le volume est très faible) ; liste des élèves inscrits."
}
