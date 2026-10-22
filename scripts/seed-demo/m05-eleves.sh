#!/usr/bin/env bash
# m05-eleves.sh — élèves, tuteurs (familles, fratries, contacts d'urgence) et historique
# scolaire des élèves venus d'un autre établissement.
#
# Les élèves sont créés AVANT leur inscription, mais leur âge et leur famille sont
# calculés d'après la classe où ils seront inscrits (m06) : une fiche de CM2 a 11 ans.

age_niveau() {   # age_niveau <nom de niveau> -> AGE
  case "$1" in
    "Petite section") AGE=3 ;; "Grande section") AGE=5 ;;
    "CI") AGE=6 ;; "CP") AGE=7 ;; "CE1") AGE=8 ;; "CE2") AGE=9 ;; "CM1") AGE=10 ;; "CM2") AGE=11 ;;
    "6ème") AGE=12 ;; "5ème") AGE=13 ;; "4ème") AGE=14 ;; "3ème") AGE=15 ;;
    "2nde") AGE=16 ;; "1ère") AGE=17 ;; "Terminale") AGE=18 ;;
    "CAP Électricité"|"BEP Comptabilité") AGE=17 ;; "Bac Pro Commerce") AGE=18 ;; "BTS Informatique de gestion") AGE=19 ;;
    *) AGE=12 ;;
  esac
}

niveau_precedent() {
  case "$1" in
    "Grande section") echo "Petite section" ;; "CP") echo "CI" ;; "CE1") echo "CP" ;; "CE2") echo "CE1" ;;
    "CM1") echo "CE2" ;; "CM2") echo "CM1" ;; "6ème") echo "CM2" ;; "5ème") echo "6ème" ;; "4ème") echo "5ème" ;;
    "3ème") echo "4ème" ;; "2nde") echo "3ème" ;; "1ère") echo "2nde" ;; "Terminale") echo "1ère" ;;
    *) echo "Niveau précédent" ;;
  esac
}

module_eleves() {
  local nb_cl=${#CLASSES_COURANTES[@]}
  if [ "$nb_cl" -eq 0 ]; then
    echo "    ✗ aucune classe pour l'année courante : lance d'abord le module « structure »" >&2
    MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  local id k tid tel
  declare -A par_mat=() tut_par_tel=() liens=() hist=()
  for id in "${ELEVE_IDS[@]}"; do par_mat["${ELEVE_MAT[$id]}"]="$id"; done
  while IFS=$'\t' read -r tid tel; do tut_par_tel["$tel"]="$tid"; done \
    < <(lecture /api/tuteurs | jq -r '.[]? | "\(.id)\t\(.telephonePrincipal)"' 2>/dev/null)
  while IFS= read -r k; do liens["$k"]=1; done \
    < <(lecture /api/eleves-tuteurs | jq -r '.[]? | "\(.eleveId)|\(.tuteurId)"' 2>/dev/null)
  while IFS= read -r k; do hist["$k"]=1; done \
    < <(lecture /api/historique-scolaire | jq -r '.[]?.eleveId' 2>/dev/null)

  local i mat cid niveau prenom nom sexe lieu adresse etab_prec statut annee_naiss mois jour corps eid
  local nom_fam_prec="" fam=0 tel_fam tel_fam2 deuxieme prenom_t lien_t tel2 moy rang decision
  for ((i = 0; i < NB_ELEVES; i++)); do
    mat=$(printf 'DEMO-%04d' $((i + 1)))
    cid="${CLASSES_COURANTES[$((i % nb_cl))]}"
    niveau="${CLASSE_NOM[$cid]% *}"
    age_niveau "$niveau"
    # Tirages faits dans un ordre fixe, même si l'élève existe déjà (suite stable).
    nom_aleatoire; prenom="$NOM_PRENOM"; nom="$NOM_FAMILLE"; sexe="$NOM_SEXE"
    if [ $((i % 4)) -eq 3 ]; then nom="$nom_fam_prec"; else fam=$((fam + 1)); nom_fam_prec="$nom"; fi   # fratrie
    alea 2; annee_naiss=$((AD - AGE - R)); alea 12; mois=$((R + 1)); alea 28; jour=$((R + 1))
    choisir "${LIEUX_NAISSANCE[@]}"; lieu="$CH"
    choisir "${QUARTIERS[@]}"; adresse="Quartier $CH, Niamey"
    etab_prec=""; if [ $((i % 5)) -eq 0 ]; then choisir "${ETABLISSEMENTS_PRECEDENTS[@]}"; etab_prec="$CH"; fi
    if   [ $((i % 23)) -eq 7 ];  then statut="TRANSFERE"
    elif [ $((i % 31)) -eq 12 ]; then statut="ABANDON"
    elif [ $((i % 37)) -eq 19 ]; then statut="DIPLOME"
    elif [ $((i % 53)) -eq 30 ]; then statut="EXCLU"
    else statut="ACTIF"; fi
    alea 100; deuxieme=$R
    choisir "${PRENOMS_M[@]}" "${PRENOMS_F[@]}"; prenom_t="$CH"
    choisir "${LIENS_PARENTE[@]}"; lien_t="$CH"
    telephone_aleatoire; tel2="$TEL"
    alea 800; moy="$((8 + R / 100)).$(printf '%02d' $((R % 100)))"; alea 30; rang=$((R + 1))
    alea 10; if [ "$R" -lt 8 ]; then decision="Admis en classe supérieure"; else decision="Passage conditionnel"; fi

    # ----- élève -----
    eid="${par_mat[$mat]:-}"
    if [ -n "$eid" ]; then
      MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
    else
      corps=$(jq -nc --arg m "$mat" --arg p "$prenom" --arg n "$nom" --arg d "$(iso "$annee_naiss-$(printf '%02d' "$mois")-$(printf '%02d' "$jour")")" \
        --arg s "${REF[statut_eleve:$statut]:-}" --arg sx "$sexe" --arg l "$lieu" --arg a "$adresse" --arg e "$etab_prec" \
        '{numeroMatricule:$m,prenom:$p,nom:$n,dateNaissance:$d,statutEleveId:$s,sexe:$sx,lieuNaissance:$l,adresse:$a}
         + (if $e != "" then {etablissementPrecedent:$e} else {} end)')
      if creer "élève $mat" /api/eleves "$corps"; then eid="$ID"; par_mat["$mat"]="$eid"; fi
    fi
    [ -z "$eid" ] && continue

    # ----- tuteur principal (partagé par la fratrie) + éventuel second tuteur -----
    tel_fam=$(printf '+227 9%07d' $((1000000 + fam * 37)))
    tid="${tut_par_tel[$tel_fam]:-}"
    if [ -z "$tid" ]; then
      corps=$(jq -nc --arg p "$prenom_t" --arg n "$nom" --arg l "$lien_t" --arg t "$tel_fam" --arg t2 "$tel2" \
        '{prenom:$p,nom:$n,lienParente:$l,telephonePrincipal:$t,telephoneSecondaire:$t2,estPayeur:true}')
      if creer "tuteur de $mat" /api/tuteurs "$corps"; then tid="$ID"; tut_par_tel["$tel_fam"]="$tid"; fi
    fi
    if [ -n "$tid" ]; then
      if [ -n "${liens["$eid|$tid"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
      elif creer "lien tuteur de $mat" /api/eleves-tuteurs "$(jq -nc --arg e "$eid" --arg t "$tid" '{eleveId:$e,tuteurId:$t,contactUrgence:true,ordrePriorite:1}')"; then liens["$eid|$tid"]=1; fi
    fi
    if [ "$deuxieme" -lt 30 ] && [ $((i % 4)) -ne 3 ]; then
      tel_fam2=$(printf '+227 8%07d' $((2000000 + fam * 41)))
      tid="${tut_par_tel[$tel_fam2]:-}"
      if [ -z "$tid" ]; then
        corps=$(jq -nc --arg p "$prenom_t" --arg n "$nom" --arg l "Tante" --arg t "$tel_fam2" '{prenom:$p,nom:$n,lienParente:$l,telephonePrincipal:$t,estPayeur:false}')
        if creer "second tuteur de $mat" /api/tuteurs "$corps"; then tid="$ID"; tut_par_tel["$tel_fam2"]="$tid"; fi
      fi
      if [ -n "$tid" ] && [ -z "${liens["$eid|$tid"]:-}" ]; then
        creer "second lien de $mat" /api/eleves-tuteurs "$(jq -nc --arg e "$eid" --arg t "$tid" '{eleveId:$e,tuteurId:$t,contactUrgence:false,ordrePriorite:2}')" && liens["$eid|$tid"]=1
      fi
    fi

    # ----- historique scolaire des élèves venus d'ailleurs -----
    if [ -n "$etab_prec" ] && [ -z "${hist[$eid]:-}" ]; then
      creer "historique scolaire de $mat" /api/historique-scolaire "$(jq -nc --arg e "$eid" --arg a "$((AD - 1))-$AD" --arg n "$etab_prec" \
        --arg nv "$(niveau_precedent "$niveau")" --argjson m "$moy" --argjson r "$rang" --arg d "$decision" \
        '{eleveId:$e,anneeScolaire:$a,nomEtablissement:$n,niveauClasse:$nv,moyenneGenerale:$m,rang:$r,decision:$d}')" && hist["$eid"]=1
    fi
    progres $((i + 1)) "$NB_ELEVES" "élèves"
  done

  plan "Élèves" "Élèves › Liste" "$NB_ELEVES élèves DEMO-0001…, avec statuts variés : Actif, Transféré, Abandon, Diplômé, Exclu. Tester recherche, tri, filtre par statut, pagination."
  plan "Élèves" "Élèves › Fiche › Vue d'ensemble" "Adresse (Niamey), lieu de naissance, établissement précédent pour 1 élève sur 5 ; tuteurs liés avec contact d'urgence ; ARCHIVER puis RÉACTIVER un élève."
  plan "Élèves" "Élèves › Fiche › Tuteurs" "Fratries : un élève sur 4 partage le tuteur du précédent (même nom de famille). ~30 % ont un second tuteur (priorité 2, non payeur)."
  plan "Élèves" "Élèves › Fiche › Historique" "Élèves venus d'un autre établissement : ligne d'historique scolaire (année, établissement, moyenne, rang, décision)."
}
