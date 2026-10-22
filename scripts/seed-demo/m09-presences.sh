#!/usr/bin/env bash
# m09-presences.sh — appels des derniers jours ouvrés pour une sélection de classes :
# présents, absents (avec ou sans motif), retards ; appel PAR COURS (matière) sur deux
# jours ; absences justifiées ou refusées. Alimente l'écran Présences, les statistiques
# d'assiduité et le tableau de bord.

module_presences() {
  local nb_cl=${#CLASSES_COURANTES[@]}
  if [ "$nb_cl" -eq 0 ] || [ "${#ELEVE_IDS[@]}" -eq 0 ]; then
    echo "    ✗ il faut des classes avec des élèves inscrits : lance d'abord « inscriptions »" >&2
    MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  declare -A deja=()
  local k
  while IFS= read -r k; do deja["$k"]=1; done \
    < <(lecture /api/presences | jq -r '.[]? | "\(.eleveId)|\(.date[0:10])|\(.matiereId // "")"' 2>/dev/null)

  # Classes retenues : réparties sur toute la liste (niveaux variés).
  local pas=$((nb_cl / NB_CLASSES_PRESENCE)); [ "$pas" -lt 1 ] && pas=1
  local classes=() i
  for ((i = 0; i < nb_cl && ${#classes[@]} < NB_CLASSES_PRESENCE; i += pas)); do classes+=("${CLASSES_COURANTES[$i]}"); done

  local codes_motifs=(MALADIE DECES FAMILLE TRANSPORT RDV_MEDICAL RELIGIEUX)
  local n jour cid eid statut motif corps matiere_cours pair absences_a_traiter=() total=0 j
  for ((n = 1; n <= JOURS_PRESENCE; n++)); do
    jour=$(jour_ouvre_avant "$n")
    for cid in "${classes[@]}"; do
      # Matière du « cours » de ce jour : la première matière affectée à la classe.
      matiere_cours=""
      pair=$(printf '%s' "${AFFECT_PAR_CLASSE[$cid]:-}" | awk '{print $1}'); matiere_cours="${pair%%:*}"
      for eid in ${INSCRITS_PAR_CLASSE[$cid]:-}; do
        alea 100
        if [ "$R" -lt 88 ]; then statut=0; elif [ "$R" -lt 96 ]; then statut=1; else statut=2; fi
        motif=""
        alea 100; if [ "$statut" = 1 ] && [ "$R" -lt 55 ]; then choisir "${codes_motifs[@]}"; motif="${REF[motif_absence:$CH]:-}"; fi
        # --- appel de la journée ---
        if [ -n "${deja["$eid|$jour|"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
        else
          corps=$(jq -nc --arg e "$eid" --arg c "$cid" --arg d "$(iso "$jour")" --argjson s "$statut" --arg m "$motif" \
            '{eleveId:$e,classeId:$c,date:$d,statut:$s} + (if $m != "" then {motifAbsenceId:$m} else {} end)')
          if creer "présence $jour" /api/presences "$corps"; then
            total=$((total + 1))
            [ "$statut" = 1 ] && [ -n "$motif" ] && absences_a_traiter+=("$ID")
          fi
        fi
        # --- appel PAR COURS, deux jours sur la période ---
        if [ -n "$matiere_cours" ] && { [ "$n" = 2 ] || [ "$n" = 5 ]; }; then
          if [ -n "${deja["$eid|$jour|$matiere_cours"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
          else
            corps=$(jq -nc --arg e "$eid" --arg c "$cid" --arg d "$(iso "$jour")" --argjson s "$statut" --arg m "$matiere_cours" \
              '{eleveId:$e,classeId:$c,date:$d,statut:$s,matiereId:$m}')
            creer "présence par cours $jour" /api/presences "$corps" >/dev/null
          fi
        fi
      done
    done
    progres "$n" "$JOURS_PRESENCE" "jours d'appel"
  done

  # Justifications : 3 absences motivées sur 4 sont acceptées, les autres refusées.
  local id idx=0 nouveau
  for id in "${absences_a_traiter[@]}"; do
    idx=$((idx + 1))
    if [ $((idx % 4)) -eq 0 ]; then nouveau=2; else nouveau=1; fi    # 1 Justifiée, 2 Non justifiée
    action "justification d'une absence" POST "/api/presences/$id/justifier" "{\"nouveauStatut\":$nouveau}" >/dev/null
  done

  plan "Présences" "Présences › Appel" "${#classes[@]} classes avec $JOURS_PRESENCE jours d'appel ; ~88 % présents, ~8 % absents, ~4 % retards. Tester l'appel du jour, la modification d'un statut et l'historique des modifications."
  plan "Présences" "Présences › Absences" "Absences avec motif (maladie, décès, famille, transport, rendez-vous médical, fête religieuse) : acceptées (Justifiée) ou refusées (Non justifiée) ; absences sans motif : En attente."
  plan "Présences" "Présences › Appel par cours" "Deux journées d'appel par cours (une matière précise) en plus de l'appel de la journée."
  plan "Statistiques" "Statistiques › Assiduité" "Taux de présence par classe calculés sur les appels ci-dessus."
}
