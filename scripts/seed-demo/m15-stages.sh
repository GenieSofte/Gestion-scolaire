#!/usr/bin/env bash
# m15-stages.sh — stages en entreprise des élèves de filière PROFESSIONNELLE (CAP, BEP,
# Bac Pro, BTS) : à venir, en cours, terminés sans note, terminés évalués (note +
# appréciation). Reprend les scénarios de test du client :
#   - le tuteur du premier stage est ensuite DÉSACTIVÉ : « Modifier » ce stage doit
#     le réafficher « (inactif — tuteur actuel) » au lieu de le faire disparaître ;
#   - un élève inscrit deux années de suite en filière pro (voir inscriptions) doit
#     voir « Nouveau stage » déduire la classe de l'année la plus récente.

module_stages() {
  local pro=() cid
  for cid in "${CLASSES_COURANTES[@]}"; do [ "${CLASSE_PRO[$cid]:-}" = "true" ] && pro+=("$cid"); done
  if [ "${#pro[@]}" -eq 0 ] || [ "${#ENS_IDS[@]}" -eq 0 ]; then
    echo "    ✗ aucune classe professionnelle ou aucun enseignant : lance d'abord les modules précédents" >&2
    MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  declare -A a_un_stage=()
  local k
  while IFS= read -r k; do a_un_stage["$k"]=1; done < <(lecture /api/stages | jq -r '.[]?.eleveId' 2>/dev/null)

  # Tuteurs possibles : enseignants actifs.
  local tuteurs=() id
  for id in "${ENS_IDS[@]}"; do [ "${ENS_ACTIF[$id]:-}" = "true" ] && tuteurs+=("$id"); done
  local eid entreprise theme tuteur nom_maitre tel_maitre profil debut fin sid note premier_tuteur="" n=0
  for cid in "${pro[@]}"; do
    for eid in ${INSCRITS_PAR_CLASSE[$cid]:-}; do
      n=$((n + 1))
      alea 100; local garde=$R; choisir "${ENTREPRISES[@]}"; entreprise="$CH"; choisir "${THEMES_STAGE[@]}"; theme="$CH"
      alea ${#tuteurs[@]}; tuteur="${tuteurs[$R]}"
      choisir "${PRENOMS_M[@]}"; nom_maitre="$CH"; choisir "${NOMS_FAMILLE[@]}"; nom_maitre="$nom_maitre $CH"
      telephone_aleatoire; tel_maitre="$TEL"; alea 4; profil=$R; alea 16; note=$((R + 5))
      [ "$garde" -ge 80 ] && continue                                    # ~20 % des élèves n'ont pas encore de stage
      [ -n "${a_un_stage[$eid]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
      case $profil in
        0) debut=$(jour_decale 10);  fin=$(jour_decale 40) ;;            # à venir
        1) debut=$(jour_decale -10); fin=$(jour_decale 20) ;;            # en cours
        2) debut=$(jour_decale -60); fin=$(jour_decale -20) ;;           # terminé, sans note
        *) debut=$(jour_decale -90); fin=$(jour_decale -30) ;;           # terminé, évalué
      esac
      [ -z "$premier_tuteur" ] && tuteur="${tuteurs[$((${#tuteurs[@]} - 1))]}"   # le dernier enseignant actif tutore le 1er stage
      if creer "stage de ${ELEVE_MAT[$eid]}" /api/stages "$(jq -nc --arg e "$eid" --arg c "$cid" --arg a "$ANNEE_ID" --arg en "$entreprise" --arg th "$theme" --arg t "$tuteur" \
          --arg nm "$nom_maitre" --arg tm "$tel_maitre" --arg d "$(iso "$debut")" --arg f "$(iso "$fin")" \
          '{eleveId:$e,classeId:$c,anneeScolaireId:$a,nomEntreprise:$en,adresseEntreprise:"Niamey",themeStage:$th,enseignantTuteurId:$t,nomMaitreStage:$nm,telephoneMaitreStage:$tm,dateDebut:$d,dateFin:$f}')"; then
        sid="$ID"; a_un_stage["$eid"]=1
        [ -z "$premier_tuteur" ] && premier_tuteur="$tuteur"
        if [ "$profil" -ge 3 ]; then
          action "évaluation du stage" PUT "/api/stages/$sid" "$(jq -nc --arg en "$entreprise" --arg th "$theme" --arg t "$tuteur" --arg nm "$nom_maitre" --arg tm "$tel_maitre" \
            --arg d "$(iso "$debut")" --arg f "$(iso "$fin")" --argjson n "$note" \
            '{nomEntreprise:$en,adresseEntreprise:"Niamey",themeStage:$th,enseignantTuteurId:$t,nomMaitreStage:$nm,telephoneMaitreStage:$tm,dateDebut:$d,dateFin:$f,noteFinale:$n,appreciation:"Stage très satisfaisant, bonne intégration dans l entreprise."}')" >/dev/null
        fi
      fi
    done
  done

  # Scénario « tuteur inactif » : on désactive le tuteur du premier stage.
  if [ -n "$premier_tuteur" ] && [ "${ENS_ACTIF[$premier_tuteur]:-}" = "true" ]; then
    action "désactivation du tuteur du premier stage" PUT "/api/enseignants/$premier_tuteur/statut" '{"actif":false}' >/dev/null \
      && sous_etape "tuteur ${ENS_CODE[$premier_tuteur]} désactivé (scénario « tuteur inactif »)"
  fi

  plan "Stages" "Stages › Liste" "Stages des élèves de CAP, BEP, Bac Pro et BTS : à venir, en cours, terminés sans note, terminés évalués (note /20 + appréciation) ; ~20 % des élèves pro sans stage. Filtre par statut, tri, recherche, pagination."
  plan "Stages" "Stages › Modifier un stage" "Le tout PREMIER stage a pour tuteur un enseignant désormais INACTIF : il doit s'afficher « (inactif — tuteur actuel) » et rester sélectionné, sans bloquer l'enregistrement."
  plan "Stages" "Stages › Nouveau stage" "Élève redoublant en filière pro (inscrit $LIB_PRECEDENTE ET $LIB_COURANTE) : la classe déduite est celle de $LIB_COURANTE."
}
