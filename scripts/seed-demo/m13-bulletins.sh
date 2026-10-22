#!/usr/bin/env bash
# m13-bulletins.sh — synthèses de période puis bulletins, pour chaque classe notée.
#
# RÈGLE DE L'API (GenererBulletinsHandler) : un bulletin généré est PUBLIÉ d'office,
# sauf si le gabarit PAR DÉFAUT de l'école impose une « validation avant publication »
# (il reste alors « Généré » jusqu'à ce que la direction le publie) ; régénérer un
# bulletin déjà publié donne « Corrigé ». D'où l'ordre ci-dessous :
#   1. ANNÉE PRÉCÉDENTE, 3 trimestres, avec le gabarit système par défaut → bulletins
#      PUBLIÉS d'emblée (les archives) ;
#   2. création d'un gabarit PAR DÉFAUT avec validation avant publication ;
#   3. ANNÉE COURANTE, 1er trimestre → bulletins « Généré », dont ~50 % sont ensuite
#      publiés par la direction (commentaire + décision), les autres restent à publier.
# Une classe n'a de bulletins que si elle a au moins une évaluation verrouillée.

NOM_GABARIT_VALIDATION="Gabarit avec validation avant publication"

# generer_bulletins <classe> <période> -> 0 si des bulletins ont été produits, 1 sinon
generer_bulletins() {
  local cid="$1" periode_id="$2"
  if ! appel POST /api/syntheses-periode/generer "$(jq -nc --arg c "$cid" --arg p "$periode_id" '{classeId:$c,periodeId:$p}')"; then
    # Aucune évaluation verrouillée : situation normale pour une classe sans note.
    [[ "$(msg_erreur)" == *"valid"* ]] || echec "synthèses de ${CLASSE_NOM[$cid]}"
    return 1
  fi
  if appel POST /api/bulletins/generer "$(jq -nc --arg c "$cid" --arg p "$periode_id" '{classeId:$c,periodeId:$p}')"; then
    MOD_CREES=$((MOD_CREES + 1)); return 0
  fi
  echec "bulletins de ${CLASSE_NOM[$cid]}"; return 1
}

module_bulletins() {
  if [ "${#CLASSES_COURANTES[@]}" -eq 0 ]; then
    echo "    ✗ aucune classe : lance d'abord les modules précédents" >&2; MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  declare -A deja=()
  local k cid periode_id id decision commentaire n_gen=0 n_pub=0 nb=0 total=$(( ${#CLASSES_COURANTES[@]} + ${#CLASSES_PRECEDENTES[@]} ))
  while IFS= read -r k; do deja["$k"]=1; done < <(lecture /api/bulletins | jq -r '.[]? | "\(.classeId)|\(.periodeId)"' 2>/dev/null | sort -u)

  # ----- 1. année précédente (publication directe) -----
  for cid in "${CLASSES_PRECEDENTES[@]}"; do
    nb=$((nb + 1))
    [ -z "${INSCRITS_PAR_CLASSE[$cid]:-}" ] || [ -z "${AFFECT_PAR_CLASSE[$cid]:-}" ] && continue
    for periode_id in "${PERIODES_PRECEDENTES[@]}"; do
      [ -z "$periode_id" ] && continue
      if [ -n "${deja["$cid|$periode_id"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
      generer_bulletins "$cid" "$periode_id" && n_gen=$((n_gen + 1))
    done
  done

  # ----- 2. gabarit par défaut avec validation avant publication -----
  local gabarits; gabarits=$(lecture /api/gabarits-bulletin)
  if [ "$(jq --arg n "$NOM_GABARIT_VALIDATION" '[.[]? | select(.nom == $n)] | length' <<<"$gabarits" 2>/dev/null)" = 0 ]; then
    creer "gabarit avec validation avant publication" /api/gabarits-bulletin "$(jq -nc --arg n "$NOM_GABARIT_VALIDATION" \
      '{nom:$n,enteteHtml:"<h2>{{etablissement}}</h2><p>Bulletin de notes — {{periode}}</p>",piedPageHtml:"<p>Cachet et signature du directeur</p>",
        configurationMisePage:null,parDefaut:true,validationAvantPublication:true}')" >/dev/null
  else MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); fi

  # ----- 3. année courante : « Généré », puis publication d'une partie -----
  for cid in "${CLASSES_COURANTES[@]}"; do
    nb=$((nb + 1))
    [ -z "${INSCRITS_PAR_CLASSE[$cid]:-}" ] || [ -z "${AFFECT_PAR_CLASSE[$cid]:-}" ] && continue
    periode_id="${PERIODES_COURANTES[0]}"; [ -z "$periode_id" ] && continue
    if [ -n "${deja["$cid|$periode_id"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
    generer_bulletins "$cid" "$periode_id" || continue
    n_gen=$((n_gen + 1))
    for id in $(lecture "/api/bulletins?classeId=$cid&periodeId=$periode_id" | jq -r '.[]? | select(.statut == 0) | .id' 2>/dev/null); do
      alea 100
      [ "$R" -ge 50 ] && continue                                    # ~50 % restent « Généré » (à publier)
      alea 100; if [ "$R" -lt 75 ]; then decision="Admis en classe supérieure"; elif [ "$R" -lt 92 ]; then decision="Passage conditionnel"; else decision="Redoublement conseillé"; fi
      choisir "Ensemble satisfaisant, poursuivre les efforts." "Bon trimestre, félicitations." "Résultats fragiles : un travail plus régulier est attendu." "Excellent travail, continuez ainsi."
      commentaire="$CH"
      action "publication d'un bulletin" POST "/api/bulletins/$id/publier" "$(jq -nc --arg c "$commentaire" --arg d "$decision" '{commentaireDirection:$c,decision:$d}')" >/dev/null && n_pub=$((n_pub + 1))
    done
    progres "$nb" "$total" "classes (synthèses + bulletins)"
  done
  sous_etape "bulletins : $n_gen jeu(x) générés par classe et période ; $n_pub bulletin(s) de l'année courante publié(s) par la direction"

  plan "Notes & bulletins" "Notes & bulletins › Bulletins (année courante)" "1er trimestre : bulletins « Généré » (gabarit avec validation avant publication) dont ~50 % PUBLIÉS par la direction avec commentaire et décision ; les autres sont à publier. Tester Publier, Régénérer (un bulletin déjà publié devient « Corrigé »), l'aperçu et l'impression."
  plan "Notes & bulletins" "Notes & bulletins › Bulletins (archives)" "Classes de l'année $LIB_PRECEDENTE : 3 trimestres, bulletins directement PUBLIÉS."
  plan "Élèves" "Fiche élève › Notes / Bulletin" "Notes par matière, moyennes pondérées par coefficient, rang ; bulletin au gabarit « Général (avec rang) » ou « Professionnel (sans rang) » selon la filière."
  plan "Paramètres" "Paramètres › Bulletins (gabarits)" "3 gabarits système (verrouillés) + « $NOM_GABARIT_VALIDATION » (par défaut, validation avant publication)."
}
