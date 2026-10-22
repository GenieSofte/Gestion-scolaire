#!/usr/bin/env bash
# m04-enseignants.sh — corps enseignant : fiches complètes (email, téléphone,
# qualification, spécialité, matières), quelques statuts variés (congé, détaché,
# archivé) et de VRAIS fichiers déposés (diplôme, contrat) pour tester le
# téléversement, la liste et le téléchargement.

# Matières réellement enseignées dans les niveaux retenus (dans l'ordre du catalogue).
calculer_matieres_utilisees() {
  MATIERES_UTILISEES=()
  local ligne code niv nom cycle t e mat utilise
  for ligne in "${MATIERES_CATALOGUE[@]}"; do
    code="${ligne%%|*}"; utilise=0
    for niv in "${NIVEAUX_CATALOGUE[@]}"; do
      IFS='|' read -r nom cycle t e mat <<<"$niv"
      niveau_retenu "$nom" || continue
      if [[ " $mat " == *" $code "* ]]; then utilise=1; break; fi
    done
    [ "$utilise" = 1 ] && MATIERES_UTILISEES+=("$code")
  done
}

# Deux matières par enseignant, fonction de son rang : garantit que chaque matière
# utilisée a au moins un titulaire dès que le nombre d'enseignants dépasse leur nombre.
matieres_de_enseignant() {   # matieres_de_enseignant <rang0> -> M1, M2 (codes)
  local u=${#MATIERES_UTILISEES[@]}
  M1="${MATIERES_UTILISEES[$(($1 % u))]}"
  M2="${MATIERES_UTILISEES[$((($1 * 3 + 1) % u))]}"
}

ascii_min() { printf '%s' "$1" | iconv -f UTF-8 -t ASCII//TRANSLIT 2>/dev/null | tr 'A-Z' 'a-z' | tr -cd 'a-z0-9'; }

nom_matiere() {   # nom_matiere <code> -> nom
  local l
  for l in "${MATIERES_CATALOGUE[@]}"; do [ "${l%%|*}" = "$1" ] && { printf '%s' "${l#*|}"; return; }; done
}

# Petit PDF valide pour les dépôts de documents.
ecrire_pdf_demo() {   # ecrire_pdf_demo <fichier> <titre>
  printf '%%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj\n3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 300 120]/Contents 4 0 R/Resources<</Font<</F1 5 0 R>>>>>>endobj\n4 0 obj<</Length 60>>stream\nBT /F1 14 Tf 20 60 Td (%s) Tj ET\nendstream\nendobj\n5 0 obj<</Type/Font/Subtype/Type1/BaseFont/Helvetica>>endobj\ntrailer<</Root 1 0 R>>\n%%%%EOF\n' "$2" > "$1"
}

# envoyer_document <enseignantId> <type> <fichier> <nom-affiché>
envoyer_document() {
  HTTP=$(curl -sS --max-time 60 -o "$TMP/rep" -w '%{http_code}' -X POST "$API/api/enseignants/$1/documents" \
         -H "Authorization: Bearer $TOKEN" -F "type=$2" -F "fichier=@$3;filename=$4;type=application/pdf" 2>/dev/null) || HTTP=000
  REP=$(<"$TMP/rep"); NB_APPELS=$((NB_APPELS + 1))
  if [[ "$HTTP" =~ ^2 ]]; then MOD_CREES=$((MOD_CREES + 1)); return 0; fi
  echec "dépôt du document $2 de $1"; return 1
}

module_enseignants() {
  calculer_matieres_utilisees
  local i id code prenom nom sexe tel email statut qualif corps m1 m2 mid1 mid2 mids
  declare -A existants=()
  for id in "${ENS_IDS[@]}"; do existants["${ENS_CODE[$id]}"]="$id"; done

  for ((i = 0; i < NB_ENSEIGNANTS; i++)); do
    code=$(printf 'ENS-%03d' $((i + 1)))
    # On tire TOUJOURS les valeurs, même si l'enseignant existe : la suite aléatoire reste stable.
    nom_aleatoire; prenom="$NOM_PRENOM"; nom="$NOM_FAMILLE"; sexe="$NOM_SEXE"
    telephone_aleatoire; tel="$TEL"
    alea 100
    if [ "$R" -lt 80 ]; then statut="ACTIF"; elif [ "$R" -lt 90 ]; then statut="CONGE"; elif [ "$R" -lt 96 ]; then statut="DETACHE"; else statut="RETRAITE"; fi
    choisir "Licence" "Master" "Maîtrise" "CAPES" "BTS" "Doctorat"; qualif="$CH"
    matieres_de_enseignant "$i"; m1="$M1"; m2="$M2"
    [ -n "${existants[$code]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
    email="$(ascii_min "$prenom").$(ascii_min "$nom")$((i + 1))@ecole-demo.ne"
    mid1="${REF[matiere:$m1]:-}"; mid2="${REF[matiere:$m2]:-}"
    mids=$(jq -nc --arg a "$mid1" --arg b "$mid2" '[$a,$b] | map(select(. != "")) | unique')
    corps=$(jq -nc --arg p "$prenom" --arg n "$nom" --arg s "${REF[statut_ens:$statut]:-}" --arg c "$code" --arg sx "$sexe" \
      --arg t "$tel" --arg q "$qualif" --arg sp "$(nom_matiere "$m1")" --arg e "$email" --argjson m "$mids" \
      '{prenom:$p,nom:$n,statutEnseignantId:$s,codeEnseignant:$c,sexe:$sx,telephone:$t,qualification:$q,specialite:$sp,email:$e,matiereIds:$m}')
    if creer "enseignant $code" /api/enseignants "$corps"; then existants["$code"]="$ID"; fi
    progres $((i + 1)) "$NB_ENSEIGNANTS" "enseignants"
  done
  charger_contexte

  # Deux enseignants archivés (désactivés) : testent le filtre « Actifs / Archivés » et
  # le fait qu'on ne leur affecte plus de classes. Seulement s'ils sont encore actifs.
  local cible
  for cible in "ENS-005" "ENS-012"; do
    id="${existants[$cible]:-}"
    [ -z "$id" ] && continue
    if [ "${ENS_ACTIF[$id]:-}" = "true" ]; then
      action "archivage de $cible" PUT "/api/enseignants/$id/statut" '{"actif":false}' && MOD_CREES=$((MOD_CREES + 1))
    fi
  done

  # Documents (vrais fichiers PDF) pour les 8 premiers enseignants.
  ecrire_pdf_demo "$TMP/diplome.pdf" "Diplome - DEMO"
  ecrire_pdf_demo "$TMP/contrat.pdf" "Contrat de travail - DEMO"
  local t deja
  for ((i = 0; i < 8 && i < ${#ENS_IDS[@]}; i++)); do
    id="${ENS_IDS[$i]}"
    deja=$(lecture "/api/enseignants/$id/documents" | jq -r '[.[]?.type] | join(" ")' 2>/dev/null)
    for t in diplome contrat_travail; do
      if [[ " $deja " == *" $t "* ]]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
      # Un enseignant sur trois n'a pas son contrat : la carte « Manquant » s'affiche.
      [ "$t" = contrat_travail ] && [ $((i % 3)) -eq 2 ] && continue
      if [ "$t" = diplome ]; then envoyer_document "$id" "$t" "$TMP/diplome.pdf" "diplome-${ENS_CODE[$id]}.pdf"
      else envoyer_document "$id" "$t" "$TMP/contrat.pdf" "contrat-${ENS_CODE[$id]}.pdf"; fi
    done
  done

  plan "Enseignants" "Enseignants › Liste" "$NB_ENSEIGNANTS enseignants ENS-001… avec statut (Actif, En congé, Détaché, Retraité) ; ENS-005 et ENS-012 ARCHIVÉS (filtre Actifs/Archivés)."
  plan "Enseignants" "Enseignants › Fiche › Vue d'ensemble" "E-mail, téléphone, qualification, spécialité et 2 matières par enseignant ; classes, charge horaire et emploi du temps une fois les affectations faites."
  plan "Enseignants" "Enseignants › Fiche › Documents" "ENS-001…ENS-008 : Diplôme fourni ; Contrat fourni SAUF ENS-003, ENS-006 (carte « Manquant »). Tester dépôt, remplacement, téléchargement ; ENS-009 et suivants : aucun document."
}
