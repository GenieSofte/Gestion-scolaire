#!/usr/bin/env bash
# m14-examens.sh — sessions d'examens nationaux, une par type d'examen dont un niveau
# est rattaché à une classe de l'année courante (BEPC, Baccalauréat, CAP, BEP, Bac Pro,
# BTS), amenées à des ÉTAPES différentes pour tester tout le circuit :
#   liste constituée → transmise → candidats convoqués → résultats reçus.

# Étape visée pour chaque type d'examen (0 liste constituée … 3 résultats reçus).
etape_cible_examen() {   # etape_cible_examen <type> -> CIBLE
  case "$1" in 1) CIBLE=3 ;; 0) CIBLE=3 ;; 4) CIBLE=2 ;; 2) CIBLE=1 ;; *) CIBLE=0 ;; esac
}

module_examens() {
  if [ "${#CLASSES_COURANTES[@]}" -eq 0 ]; then
    echo "    ✗ aucune classe : lance d'abord les modules précédents" >&2; MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  declare -A sessions=() etapes=()
  local k a b c
  while IFS=$'\t' read -r a b c; do sessions["$a"]="$b"; etapes["$a"]="$c"; done \
    < <(lecture /api/sessions-examen | jq -r --arg an "$ANNEE_ID" '.[]? | select(.anneeScolaireId == $an) | "\(.type)\t\(.id)\t\(.etape)"' 2>/dev/null)

  local l nom cycle typeens examen mat type cid classes_json sid etape resultat n_cand
  local -A classes_par_type=()
  for l in "${NIVEAUX_CATALOGUE[@]}"; do
    IFS='|' read -r nom cycle typeens examen mat <<<"$l"
    [ -z "$examen" ] && continue
    niveau_retenu "$nom" || continue
    for cid in "${CLASSES_COURANTES[@]}"; do
      [ "$(niveau_de_classe "$cid")" = "$nom" ] && classes_par_type["$examen"]+="$cid "
    done
  done

  for type in 0 1 2 3 4 5; do
    [ -z "${classes_par_type[$type]:-}" ] && continue
    classes_json=$(printf '%s\n' ${classes_par_type[$type]} | jq -R . | jq -sc .)
    sid="${sessions[$type]:-}"; etape="${etapes[$type]:-0}"
    if [ -n "$sid" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
    else
      creer "session d'examen type $type" /api/sessions-examen "$(jq -nc --argjson t "$type" --arg a "$ANNEE_ID" --argjson c "$classes_json" '{type:$t,anneeScolaireId:$a,classeIds:$c}')" || continue
      sid="$ID"; etape=0
    fi
    etape_cible_examen "$type"
    [ "$CIBLE" -ge 1 ] && [ "$etape" -lt 1 ] && action "transmission de la session $type" POST "/api/sessions-examen/$sid/exporter" >/dev/null
    [ "$CIBLE" -ge 2 ] && [ "$etape" -lt 2 ] && action "convocation de la session $type" POST "/api/sessions-examen/$sid/convoquer" >/dev/null
    if [ "$CIBLE" -ge 3 ] && [ "$etape" -lt 3 ]; then
      n_cand=0
      for cand in $(lecture "/api/sessions-examen/$sid/candidats" | jq -r '.[]? | select(.resultat == 0 or .resultat == null) | .id' 2>/dev/null); do
        # BEPC : 60 % des résultats seulement (le reste est « En attente ») ; Baccalauréat : tous, 80 % d'admis.
        alea 100
        [ "$type" = 0 ] && [ "$R" -ge 60 ] && continue
        alea 100; if [ "$R" -lt 80 ]; then resultat=1; else resultat=2; fi
        action "résultat d'un candidat" POST "/api/sessions-examen/$sid/candidats/$cand/resultat" "{\"resultat\":$resultat}" >/dev/null && n_cand=$((n_cand + 1))
      done
    fi
  done

  plan "Examens" "Examens nationaux › Sessions" "Une session par type d'examen rattaché à une classe : BEPC (3ème), Baccalauréat (Terminale), CAP, BEP, Bac Pro, BTS. États : Liste constituée (BEP, BTS), Transmise (CAP), Convoqués (Bac Pro), Résultats reçus (Baccalauréat complet, BEPC partiel)."
  plan "Examens" "Examens › Candidats" "Candidats détectés depuis les classes ; résultats Admis / Ajourné / En attente ; annulation de la convocation ou de la transmission."
  plan "Paramètres" "Paramètres › Académique › Niveaux" "Chaque niveau d'examen porte son type d'examen associé (3ème → BEPC, Terminale → Baccalauréat, CAP, BEP, Bac Pro, BTS)."
}
