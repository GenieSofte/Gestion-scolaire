#!/usr/bin/env bash
# m03-structure.sh — structure académique : 2 années scolaires, 6 périodes de
# notation, barème, matières, niveaux, classes (année courante + quelques classes
# de l'année précédente) et coefficients par niveau.

niveau_retenu() {   # niveau_retenu <nom> -> 0 si le volume choisi le retient
  local n
  for n in "${NIVEAUX_RETENUS[@]}"; do [ "$n" = "$1" ] && return 0; done
  return 1
}

# Nombre de classes d'un niveau : 1 pour le préscolaire, le primaire et le professionnel,
# jusqu'à 3 pour le collège et le lycée général, plafonné par le volume choisi.
nb_classes_niveau() {   # nb_classes_niveau <cycle> <typeEnseignement>
  local base=1
  if [ "$2" = 0 ] && { [ "$1" = 1 ] || [ "$1" = 2 ]; }; then base=3; fi
  [ "$base" -gt "$NB_CLASSES_MAX" ] && base=$NB_CLASSES_MAX
  echo "$base"
}

capacite_classe() {   # capacite_classe <cycle> <typeEnseignement> -> CAP
  if [ "$2" = 1 ]; then alea 11; CAP=$((20 + R))
  else case "$1" in 3) alea 7; CAP=$((24 + R)) ;; 0) alea 11; CAP=$((35 + R)) ;; *) alea 16; CAP=$((40 + R)) ;; esac
  fi
}

filiere_pour() {   # filiere_pour <niveau> <index de classe> -> nom de filière (ou vide)
  case "$1" in
    "2nde"|"1ère"|"Terminale")
      case "$2" in 0) echo "Sciences Expérimentales" ;; 1) echo "Sciences Économiques et Sociales" ;; *) echo "Lettres et Philosophie" ;; esac ;;
    "CAP Électricité") echo "Électrotechnique" ;;
    "BEP Comptabilité") echo "Comptabilité-Gestion" ;;
    "Bac Pro Commerce") echo "Commerce et Vente" ;;
    "BTS Informatique de gestion") echo "Informatique de gestion" ;;
  esac
}

# classe_creer_si_absent <annéeId> <nom> <niveauId> <cycle> <typeEns> <filière> -> ID
classe_creer_si_absent() {
  local annee="$1" nom="$2" niveau="$3" cycle="$4" typeens="$5" filiere="$6" corps
  ID="${CLASSE_PAR_CLE[$annee|$nom]:-}"
  if [ -n "$ID" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); return 0; fi
  capacite_classe "$cycle" "$typeens"
  alea 24
  corps=$(jq -nc --arg n "$nom" --arg ni "$niveau" --arg a "$annee" --argjson c "$cycle" --argjson t "$typeens" \
            --argjson cap "$CAP" --arg salle "Salle $((R + 1))" --arg f "$filiere" \
            '{nom:$n,niveauClasseId:$ni,anneeScolaireId:$a,cycle:$c,typeEnseignement:$t,capacite:$cap,salle:$salle}
             + (if $f != "" then {filiereId:$f} else {} end)')
  if creer "classe $nom" /api/classes "$corps"; then
    CLASSE_NOM[$ID]="$nom"; CLASSE_PAR_CLE["$annee|$nom"]="$ID"
    if [ "$annee" = "$ANNEE_ID" ]; then CLASSES_COURANTES+=("$ID"); else CLASSES_PRECEDENTES+=("$ID"); fi
  fi
}

module_structure() {
  local lib l deb fin i nom ligne cycle typeens examen matieres code

  # ----- années scolaires -----
  for lib in "$LIB_PRECEDENTE|$((AD - 1))-10-01|$AD-06-30" "$LIB_COURANTE|$AD-10-01|$((AD + 1))-06-30"; do
    IFS='|' read -r l deb fin <<<"$lib"
    ref_assurer annee /api/annees-scolaires libelle "$l" "$(jq -nc --arg l "$l" --arg d "$(iso "$deb")" --arg f "$(iso "$fin")" '{libelle:$l,dateDebut:$d,dateFin:$f}')"
  done
  ANNEE_ID="${REF[annee:$LIB_COURANTE]:-}"
  ANNEE_PREC_ID="${REF[annee:$LIB_PRECEDENTE]:-}"
  if [ -z "$ANNEE_ID" ] || [ -z "$ANNEE_PREC_ID" ]; then echo "    ✗ années scolaires indisponibles, module interrompu" >&2; MOD_ECHECS=$((MOD_ECHECS + 1)); return 1; fi

  # ----- périodes de notation (3 par année) -----
  local annees=("$ANNEE_PREC_ID" "$ANNEE_ID") k a jeu
  for k in 0 1; do
    a="${annees[$k]}"
    if [ "$k" = 0 ]; then jeu=("${T_PRECEDENT[@]}"); else jeu=("${T_COURANT[@]}"); fi
    for i in 0 1 2; do
      nom="${NOMS_PERIODES[$i]}"
      if [ -n "${REF[periode:$a:$nom]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
      IFS='|' read -r deb fin <<<"${jeu[$i]}"
      creer "période $nom" /api/periodes-notation "$(jq -nc --arg a "$a" --arg n "$nom" --arg d "$(iso "$deb")" --arg f "$(iso "$fin")" '{anneeScolaireId:$a,nom:$n,dateDebut:$d,dateFin:$f}')" \
        && REF["periode:$a:$nom"]="$ID"
    done
  done

  # ----- barème de notation -----
  if [ "$(lecture /api/baremes-notation | jq 'length' 2>/dev/null || echo 0)" = 0 ]; then
    creer "barème /20" /api/baremes-notation '{"noteMaximale":20}'
  else MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); fi

  # ----- matières -----
  for ligne in "${MATIERES_CATALOGUE[@]}"; do
    IFS='|' read -r code nom <<<"$ligne"
    ref_assurer matiere /api/matieres code "$code" "$(jq -nc --arg c "$code" --arg n "$nom" '{code:$c,nom:$n}')"
  done

  # ----- niveaux + classes de l'année courante -----
  for ligne in "${NIVEAUX_CATALOGUE[@]}"; do
    IFS='|' read -r nom cycle typeens examen matieres <<<"$ligne"
    niveau_retenu "$nom" || continue
    ref_assurer niveau /api/niveaux-classes nom "$nom" "$(jq -nc --arg n "$nom" --argjson c "$cycle" --arg e "$examen" \
        '{nom:$n,cycle:$c} + (if $e != "" then {typeExamenAssocie:($e|tonumber)} else {} end)')"
    local niveau_id="${REF[niveau:$nom]:-}"
    [ -z "$niveau_id" ] && continue
    local nb lettres=(A B C) idx
    nb=$(nb_classes_niveau "$cycle" "$typeens")
    for ((idx = 0; idx < nb; idx++)); do
      local f="" fid=""
      f=$(filiere_pour "$nom" "$idx")
      [ -n "$f" ] && fid="${REF[filiere:$f]:-}"
      classe_creer_si_absent "$ANNEE_ID" "$nom ${lettres[$idx]}" "$niveau_id" "$cycle" "$typeens" "$fid"
    done
  done

  # ----- quelques classes de l'année PRÉCÉDENTE (historique, bulletins archivés, scénario multi-années) -----
  for nom in "3ème" "Terminale" "CAP Électricité" "Bac Pro Commerce" "6ème"; do
    niveau_retenu "$nom" || continue
    ligne=""
    local l2
    for l2 in "${NIVEAUX_CATALOGUE[@]}"; do [ "${l2%%|*}" = "$nom" ] && ligne="$l2"; done
    IFS='|' read -r _ cycle typeens _ _ <<<"$ligne"
    local f2 fid2=""
    f2=$(filiere_pour "$nom" 0); [ -n "$f2" ] && fid2="${REF[filiere:$f2]:-}"
    [ -n "${REF[niveau:$nom]:-}" ] && classe_creer_si_absent "$ANNEE_PREC_ID" "$nom A" "${REF[niveau:$nom]}" "$cycle" "$typeens" "$fid2"
  done

  # ----- coefficients par niveau (année courante) -----
  declare -A coef_existants=()
  while IFS= read -r k; do coef_existants[$k]=1; done \
    < <(lecture /api/coefficients-matiere | jq -r '.[]? | "\(.matiereId)|\(.niveauClasseId)|\(.anneeScolaireId)"' 2>/dev/null)
  for ligne in "${NIVEAUX_CATALOGUE[@]}"; do
    IFS='|' read -r nom cycle typeens examen matieres <<<"$ligne"
    niveau_retenu "$nom" || continue
    for code in $matieres; do
      local mid="${REF[matiere:$code]:-}" nid="${REF[niveau:$nom]:-}"
      [ -z "$mid" ] || [ -z "$nid" ] && continue
      if [ -n "${coef_existants["$mid|$nid|$ANNEE_ID"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
      creer "coefficient $code/$nom" /api/coefficients-matiere "$(jq -nc --arg m "$mid" --arg n "$nid" --arg a "$ANNEE_ID" --argjson c "${COEF_MATIERE[$code]:-1}" \
        '{matiereId:$m,niveauClasseId:$n,anneeScolaireId:$a,coefficient:$c}')"
    done
  done

  plan "Classes" "Classes › Liste" "${#NIVEAUX_RETENUS[@]} niveaux (préscolaire, primaire, collège, lycée, filières professionnelles CAP/BEP/Bac Pro/BTS), plusieurs classes par niveau ; classes de lycée rattachées à une filière ; 5 classes aussi sur l'année précédente."
  plan "Matières" "Matières › Liste / Fiche" "20 matières avec code et coefficient par niveau (Mathématiques ×4, Électrotechnique ×5 en CAP...)."
  plan "Paramètres" "Paramètres › Académique › Années et périodes" "2 années ($LIB_PRECEDENTE, $LIB_COURANTE) ; 3 trimestres chacune ; le 1er trimestre courant est EN COURS."
}
