#!/usr/bin/env bash
# m08-edt.sh — emploi du temps de l'année courante : 2 ou 3 créneaux par affectation,
# sans conflit de classe ni d'enseignant (jamais deux cours au même moment pour une
# même classe ou un même enseignant). Les relances complètent sans créer de doublon.

SLOTS_EDT=("08:00:00-09:00:00" "09:00:00-10:00:00" "10:15:00-11:15:00" "11:15:00-12:15:00" "14:00:00-15:00:00" "15:00:00-16:00:00")

module_edt() {
  if [ "${#CLASSES_COURANTES[@]}" -eq 0 ]; then
    echo "    ✗ aucune classe : lance d'abord « structure »" >&2; MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  declare -A classe_occupee=() prof_occupe=() deja_par_couple=()
  local s idx cid ens mid jour slot plage debut fin salle pair nb deja place essai total=0 niveau code coef cible
  # Créneaux existants -> cases déjà prises.
  while IFS=$'\t' read -r cid ens mid jour debut; do
    idx=-1
    for s in "${!SLOTS_EDT[@]}"; do [ "${SLOTS_EDT[$s]%-*}" = "${debut:0:8}" ] && idx=$s; done
    classe_occupee["$cid|$jour|$idx"]=1; prof_occupe["$ens|$jour|$idx"]=1
    deja_par_couple["$cid|$mid"]=$(( ${deja_par_couple["$cid|$mid"]:-0} + 1 ))
  done < <(lecture "/api/creneaux-edt?anneeScolaireId=$ANNEE_ID" | jq -r '.[]? | [.classeId,.enseignantId,.matiereId,.jourSemaine,.heureDebut]|@tsv' 2>/dev/null)

  for cid in "${CLASSES_COURANTES[@]}"; do
    for pair in ${AFFECT_PAR_CLASSE[$cid]:-}; do
      mid="${pair%%:*}"; ens="${pair##*:}"
      # 3 créneaux pour les matières à fort coefficient, 2 sinon.
      cible=2
      for code in MATH FRA ELE COM VEN MEC; do
        [ "${REF[matiere:$code]:-}" = "$mid" ] && cible=3
      done
      deja="${deja_par_couple["$cid|$mid"]:-0}"
      place=$deja
      for ((essai = 0; essai < 30 && place < cible; essai++)); do
        alea 100; if [ "$R" -lt 8 ]; then jour=6; else alea 5; jour=$((R + 1)); fi   # parfois le samedi matin
        alea ${#SLOTS_EDT[@]}; idx=$R
        [ "$jour" = 6 ] && [ "$idx" -gt 3 ] && continue                              # pas de cours le samedi après-midi
        [ -n "${classe_occupee["$cid|$jour|$idx"]:-}" ] && continue
        [ -n "${prof_occupe["$ens|$jour|$idx"]:-}" ] && continue
        plage="${SLOTS_EDT[$idx]}"; debut="${plage%-*}"; fin="${plage#*-}"
        alea 24; salle="Salle $((R + 1))"
        if creer "créneau ${CLASSE_NOM[$cid]}" /api/creneaux-edt \
            "$(jq -nc --arg c "$cid" --arg m "$mid" --arg e "$ens" --arg a "$ANNEE_ID" --argjson j "$jour" --arg d "$debut" --arg f "$fin" --arg s "$salle" \
                '{classeId:$c,matiereId:$m,enseignantId:$e,anneeScolaireId:$a,jourSemaine:$j,heureDebut:$d,heureFin:$f,salle:$s}')"; then
          classe_occupee["$cid|$jour|$idx"]=1; prof_occupe["$ens|$jour|$idx"]=1; place=$((place + 1)); total=$((total + 1))
        else
          classe_occupee["$cid|$jour|$idx"]=1   # refusé (conflit côté serveur) : on n'insiste pas sur cette case
        fi
      done
    done
  done

  plan "Emploi du temps" "Emploi du temps › Classe" "Choisir une classe : grille hebdomadaire (lun-ven, quelques cours le samedi matin), sans chevauchement ; matières à fort coefficient (Maths, Français, matières techniques) sur 3 créneaux."
  plan "Emploi du temps" "Emploi du temps › Enseignant" "Choisir un enseignant : son planning se déduit de ses affectations ; aucun enseignant à deux endroits en même temps. ENS-005 / ENS-012 (archivés) : planning vide."
}
