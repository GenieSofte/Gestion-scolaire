#!/usr/bin/env bash
# m12-finances.sh — module Finances complet :
#   1. référentiels : types de frais, périodes de frais, modes de paiement, catégories de dépense ;
#   2. grille tarifaire : tarifs généraux et tarifs PAR NIVEAU de classe ;
#   3. échéanciers : assignation par période et multi-périodes (lot), réductions ;
#   4. paiements : soldés, partiels, impayés, paiement groupé, reçus annulés ;
#   5. dépenses : catégories, justificatifs, dépenses annulées.
# Règles de l'Api respectées : un seul échéancier par (élève, type, période) ; chaque
# paiement porte un numéro de reçu UNIQUE et ne dépasse jamais le solde.

# Montant par cycle pour la scolarité (FCFA par trimestre).
tarif_scolarite() {   # tarif_scolarite <cycle> <typeEnseignement> -> TARIF
  if [ "$2" = 1 ]; then TARIF=65000; return; fi
  case "$1" in 3) TARIF=20000 ;; 0) TARIF=30000 ;; 1) TARIF=42000 ;; *) TARIF=52000 ;; esac
}

fin_referentiels() {
  local c code nom
  for c in "SCOL|Scolarité|true|true|45000" "INSCR|Frais d'inscription|true|false|15000" "CANT|Cantine|false|true|12000" \
           "TRANSP|Transport scolaire|false|true|18000" "UNIF|Uniforme|false|false|8000" "EXAM|Frais d'examen|false|false|10000"; do
    IFS='|' read -r code nom obl rec def <<<"$c"
    ref_assurer type_frais /api/types-frais code "$code" "$(jq -nc --arg c "$code" --arg n "$nom" --argjson o "$obl" --argjson r "$rec" --argjson d "$def" \
      '{nom:$n,code:$c,obligatoire:$o,recurrent:$r,montantDefaut:$d}')"
  done
  for c in "T1|1er trimestre" "T2|2e trimestre" "T3|3e trimestre" "ANNEE|Année complète"; do
    IFS='|' read -r code nom <<<"$c"
    ref_assurer periode_frais /api/periodes-frais code "$code" "$(jq -nc --arg c "$code" --arg l "$nom" '{code:$c,libelle:$l}')"
  done
  for c in "ESPECES|Espèces" "VIREMENT|Virement bancaire" "MOBILE|Mobile Money" "CHEQUE|Chèque"; do
    IFS='|' read -r code nom <<<"$c"
    ref_assurer mode_paiement /api/modes-paiement code "$code" "$(jq -nc --arg c "$code" --arg l "$nom" '{code:$c,libelle:$l}')"
  done
  for nom in "Salaires et charges" "Fournitures scolaires" "Maintenance et réparations" "Eau et électricité" "Transport scolaire" "Événements et sorties" "Communication"; do
    ref_assurer categorie_depense /api/categories-depense nom "$nom" "$(jq -nc --arg n "$nom" '{nom:$n}')"
  done
}

fin_grilles() {
  declare -A existe=()
  local k
  while IFS= read -r k; do existe["$k"]=1; done \
    < <(lecture /api/grilles-tarifaires | jq -r '.[]? | "\(.typeFraisId)|\(.periodeFraisId)|\(.secteur)|\(.typeEnseignement)|\(.niveauClasseId // "")"' 2>/dev/null)

  # grille_creer <type> <période> <typeEns> <montant> [niveauId]
  grille_creer() {
    local clef="${REF[type_frais:$1]}|${REF[periode_frais:$2]}|0|$3|${5:-}"
    if [ -n "${existe[$clef]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); return 0; fi
    creer "grille $1/$2" /api/grilles-tarifaires "$(jq -nc --arg t "${REF[type_frais:$1]}" --arg p "${REF[periode_frais:$2]}" --argjson e "$3" --argjson m "$4" --arg n "${5:-}" \
      '{typeFraisId:$t,periodeFraisId:$p,secteur:0,typeEnseignement:$e,montant:$m} + (if $n != "" then {niveauClasseId:$n} else {} end)')" && existe["$clef"]=1
  }
  local p te l nom cycle typeens examen mat
  # Tarifs généraux (toutes classes).
  for p in T1 T2 T3; do
    grille_creer SCOL "$p" 0 45000; grille_creer SCOL "$p" 1 65000
    grille_creer CANT "$p" 0 12000; grille_creer CANT "$p" 1 12000
    grille_creer TRANSP "$p" 0 18000; grille_creer TRANSP "$p" 1 18000
  done
  for te in 0 1; do
    grille_creer INSCR ANNEE "$te" 15000; grille_creer UNIF ANNEE "$te" 8000; grille_creer EXAM ANNEE "$te" 10000
  done
  # Tarifs de scolarité PAR NIVEAU (priment sur le tarif général).
  for l in "${NIVEAUX_CATALOGUE[@]}"; do
    IFS='|' read -r nom cycle typeens examen mat <<<"$l"
    niveau_retenu "$nom" || continue
    [ -z "${REF[niveau:$nom]:-}" ] && continue
    tarif_scolarite "$cycle" "$typeens"
    for p in T1 T2 T3; do grille_creer SCOL "$p" "$typeens" "$TARIF" "${REF[niveau:$nom]}"; done
  done
}

module_finances() {
  fin_referentiels
  fin_grilles
  [ "${#ELEVE_IDS[@]}" -eq 0 ] && { sous_etape "(aucun élève : échéanciers, paiements ignorés)"; return 0; }
  charger_contexte
  fin_echeanciers
  fin_paiements
  fin_depenses
}

declare -A TARIF_CACHE=()

# resoudre_tarif <classeId> <codeType> <codePériode> -> TARIF (entier, 0 si aucune grille)
resoudre_tarif() {
  local clef="$1|$2|$3" t
  if [ -z "${TARIF_CACHE[$clef]:-}" ]; then
    t=$(lecture "/api/grilles-tarifaires/resoudre?typeFraisId=${REF[type_frais:$2]}&periodeFraisId=${REF[periode_frais:$3]}&classeId=$1")
    t="${t%%.*}"; [[ "$t" =~ ^[0-9]+$ ]] || t=0
    TARIF_CACHE["$clef"]="$t"
  fi
  TARIF="${TARIF_CACHE[$clef]}"
}

fin_echeanciers() {
  declare -A existe=()
  local k
  while IFS= read -r k; do existe["$k"]=1; done \
    < <(lecture /api/echeanciers | jq -r '.[]? | "\(.eleveId)|\(.typeFraisId)|\(.periodeFraisId)"' 2>/dev/null)
  eleves_eligibles
  local nb=${#ELIGIBLES[@]} i eid cid red motif profil p manquantes periodes_json due_t1 due_t2 due_t3 echeance
  due_t2="$((AD + 1))-01-31"; due_t3="$((AD + 1))-04-30"
  local motifs=("Bourse d'excellence" "Fratrie" "Enfant d'enseignant" "Situation sociale")
  local TFS="${REF[type_frais:SCOL]:-}"
  [ -z "$TFS" ] && { echo "    ✗ types de frais absents" >&2; MOD_ECHECS=$((MOD_ECHECS + 1)); return 1; }

  for ((i = 0; i < nb; i++)); do
    eid="${ELIGIBLES[$i]}"; cid="${INSCRIT_CLASSE["$eid|$ANNEE_ID"]}"
    # Tirages d'abord (suite stable), décisions ensuite.
    alea 100; profil=$R
    alea 100; red=0; motif=""
    if [ "$R" -lt 10 ]; then choisir "${motifs[@]}"; motif="$CH"; red=1; fi
    alea 100; local cant=$R; alea 100; local transp=$R; alea 100; local insc=$R; alea 100; local unif=$R
    alea 100; if [ "$R" -lt 30 ]; then due_t1=$(jour_decale -20); else due_t1=$(jour_decale 25); fi     # 30 % déjà en retard

    resoudre_tarif "$cid" SCOL T1
    local tarif=$TARIF montant_red=0
    [ "$tarif" -le 0 ] && continue
    [ "$red" = 1 ] && montant_red=$((tarif / 5 / 1000 * 1000))                                          # 20 %, arrondi au millier

    # ----- scolarité : 70 % des élèves sur 3 trimestres (lot), 15 % sur le 1er seulement, 15 % non assignés -----
    if [ "$profil" -lt 85 ]; then
      if [ "$profil" -lt 70 ]; then periodes_a_creer=(T1 T2 T3); else periodes_a_creer=(T1); fi
      manquantes=(); periodes_json=""
      for p in "${periodes_a_creer[@]}"; do
        [ -n "${existe["$eid|$TFS|${REF[periode_frais:$p]}"]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
        case "$p" in T1) echeance="$due_t1" ;; T2) echeance="$due_t2" ;; *) echeance="$due_t3" ;; esac
        manquantes+=("$p")
        periodes_json+="${periodes_json:+,}{\"periodeFraisId\":\"${REF[periode_frais:$p]}\",\"echeance\":\"$(iso "$echeance")\"}"
      done
      periodes_json="[$periodes_json]"
      if [ "${#manquantes[@]}" -ge 2 ]; then
        if creer "assignation multi-périodes" /api/echeanciers/lot "$(jq -nc --arg e "$eid" --arg t "$TFS" --argjson m "$tarif" --argjson ps "$periodes_json" --argjson r "$montant_red" --arg mo "$motif" \
            '{eleveId:$e,typeFraisId:$t,montantTotal:$m,periodes:$ps,montantReduction:$r,motifReduction:(if $mo=="" then null else $mo end)}')"; then
          for p in "${manquantes[@]}"; do existe["$eid|$TFS|${REF[periode_frais:$p]}"]=1; done
        fi
      elif [ "${#manquantes[@]}" -eq 1 ]; then
        p="${manquantes[0]}"; case "$p" in T1) echeance="$due_t1" ;; T2) echeance="$due_t2" ;; *) echeance="$due_t3" ;; esac
        creer "échéancier scolarité" /api/echeanciers "$(jq -nc --arg e "$eid" --arg t "$TFS" --arg pf "${REF[periode_frais:$p]}" --argjson m "$tarif" --arg d "$(iso "$echeance")" --argjson r "$montant_red" --arg mo "$motif" \
          '{eleveId:$e,typeFraisId:$t,periodeFraisId:$pf,montantTotal:$m,echeance:$d,montantReduction:$r,motifReduction:(if $mo=="" then null else $mo end)}')" && existe["$eid|$TFS|${REF[periode_frais:$p]}"]=1
      fi
    fi

    # ----- frais optionnels (1 échéancier chacun, sans réduction) -----
    local opt code per seuil
    for opt in "CANT|T1|$cant|40" "TRANSP|T1|$transp|22" "INSCR|ANNEE|$insc|70" "UNIF|ANNEE|$unif|18"; do
      IFS='|' read -r code per tirage seuil <<<"$opt"
      [ "$tirage" -ge "$seuil" ] && continue
      [ -n "${existe["$eid|${REF[type_frais:$code]}|${REF[periode_frais:$per]}"]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
      resoudre_tarif "$cid" "$code" "$per"; [ "$TARIF" -le 0 ] && continue
      creer "échéancier $code" /api/echeanciers "$(jq -nc --arg e "$eid" --arg t "${REF[type_frais:$code]}" --arg pf "${REF[periode_frais:$per]}" --argjson m "$TARIF" --arg d "$(iso "$due_t1")" \
        '{eleveId:$e,typeFraisId:$t,periodeFraisId:$pf,montantTotal:$m,echeance:$d,montantReduction:0}')" && existe["$eid|${REF[type_frais:$code]}|${REF[periode_frais:$per]}"]=1
    done
    progres $((i + 1)) "$nb" "élèves assignés"
  done
}

fin_paiements() {
  local ech; ech=$(lecture /api/echeanciers)
  local t1="${REF[periode_frais:T1]:-}" an="${REF[periode_frais:ANNEE]:-}"
  # Échéanciers exigibles (1er trimestre, année complète) encore intacts : id, élève, solde.
  # « Intact » = aucun paiement, MÊME ANNULÉ : annuler le reçu d'un paiement unique rouvre le solde
  # de l'échéancier (montantPaye retombe à 0) ; sans cette exclusion, une relance le repayerait.
  local a_payer deja_payes
  deja_payes=$(lecture /api/paiements | jq -c '[.[]?.echeancierId] | map({(.): true}) | add // {}' 2>/dev/null)
  [ -z "$deja_payes" ] && deja_payes='{}'
  a_payer=$(jq -r --arg t1 "$t1" --arg an "$an" --argjson dp "$deja_payes" '[.[]? | select((.periodeFraisId==$t1 or .periodeFraisId==$an) and (.montantPaye // 0) == 0 and (.solde // 0) > 0 and ($dp[.id] | not))] | .[] | "\(.id)\t\(.eleveId)\t\(.solde|floor)"' <<<"$ech" 2>/dev/null)
  local compteur; compteur=$(lecture /api/recus | jq 'length' 2>/dev/null || echo 0)
  local modes=(ESPECES VIREMENT MOBILE CHEQUE) id eid solde mode montant n=0 jours ref payes_lot=0
  declare -A deja_lot=() par_eleve=()
  local ligne
  # Le sort d'un échéancier (soldé, partiel, impayé...) découle d'une EMPREINTE de son identifiant,
  # jamais d'un tirage dans l'ordre de lecture : sinon une relance paierait les impayés prévus.
  local hx
  while IFS=$'\t' read -r id eid solde; do
    [ -z "$id" ] && continue
    hx="${id//-/}"; [ $((16#${hx:0:8} % 100)) -ge 75 ] && continue      # destiné à rester IMPAYÉ
    par_eleve["$eid"]+="$id:$solde "
  done <<<"$a_payer"

  numero_recu() { compteur=$((compteur + 1)); NUM=$(printf 'DEMO-REC-%05d' "$compteur"); }

  # ----- paiements GROUPÉS : jusqu'à 8 élèves qui règlent deux échéanciers d'un coup -----
  local e pairs p1 p2 lignes
  for e in "${!par_eleve[@]}"; do
    [ "$payes_lot" -ge 8 ] && break
    read -r p1 p2 _ <<<"${par_eleve[$e]}"
    [ -z "$p2" ] && continue
    choisir "${modes[@]}"; mode="$CH"; alea 30; jours=$((0 - R - 1))
    numero_recu; local n1="$NUM"; numero_recu; local n2="$NUM"
    lignes=$(jq -nc --arg a "${p1%%:*}" --argjson ma "${p1##*:}" --arg na "$n1" --arg b "${p2%%:*}" --argjson mb "${p2##*:}" --arg nb "$n2" \
      '[{echeancierId:$a,montant:$ma,numeroRecu:$na,motifRecu:"Règlement groupé"},{echeancierId:$b,montant:$mb,numeroRecu:$nb,motifRecu:"Règlement groupé"}]')
    if creer "paiement groupé" /api/paiements/lot "$(jq -nc --arg e "$e" --arg m "${REF[mode_paiement:$mode]}" --arg d "$(iso_decale "$jours")" --argjson l "$lignes" '{eleveId:$e,modePaiementId:$m,datePaiement:$d,lignes:$l}')"; then
      payes_lot=$((payes_lot + 1)); deja_lot["${p1%%:*}"]=1; deja_lot["${p2%%:*}"]=1
    fi
  done

  # ----- paiements simples : soldés 35 %, partiels 30 %, en deux fois 10 %, impayés 25 % -----
  while IFS=$'\t' read -r id eid solde; do
    [ -z "$id" ] && continue
    n=$((n + 1))
    hx="${id//-/}"; local profil=$((16#${hx:0:8} % 100))                      # stable d'un lancement à l'autre
    choisir "${modes[@]}"; mode="$CH"; alea 40; jours=$((0 - R - 1)); alea 40; local pct=$((40 + R))
    [ -n "${deja_lot[$id]:-}" ] && continue
    [ "$profil" -ge 75 ] && continue                                         # impayé : aucun paiement
    ref=""; [ "$mode" = VIREMENT ] || [ "$mode" = MOBILE ] && ref="TRX-$((100000 + n * 17))"
    if [ "$profil" -lt 35 ]; then montant=$solde
    else montant=$(( solde * pct / 100 / 500 * 500 )); [ "$montant" -le 0 ] && montant=500; fi
    numero_recu
    creer "paiement" /api/paiements "$(jq -nc --arg e "$eid" --arg ec "$id" --argjson m "$montant" --arg d "$(iso_decale "$jours")" --arg mo "${REF[mode_paiement:$mode]}" --arg r "$ref" --arg nr "$NUM" \
      '{eleveId:$e,echeancierId:$ec,montant:$m,datePaiement:$d,modePaiementId:$mo,referenceTransaction:(if $r=="" then null else $r end),numeroRecu:$nr,motifRecu:"Frais de scolarité"}')" >/dev/null
    if [ "$profil" -ge 65 ] && [ "$profil" -lt 75 ] && [ $((solde - montant)) -gt 0 ]; then   # second versement qui solde
      numero_recu
      creer "second paiement" /api/paiements "$(jq -nc --arg e "$eid" --arg ec "$id" --argjson m "$((solde - montant))" --arg d "$(iso_decale "$((jours + 12 > -1 ? -1 : jours + 12))")" --arg mo "${REF[mode_paiement:ESPECES]}" --arg nr "$NUM" \
        '{eleveId:$e,echeancierId:$ec,montant:$m,datePaiement:$d,modePaiementId:$mo,referenceTransaction:null,numeroRecu:$nr,motifRecu:"Solde"}')" >/dev/null
    fi
  done <<<"$a_payer"

  # ----- reçus annulés : trois, avec motif -----
  local deja_annules
  deja_annules=$(lecture /api/recus | jq '[.[]? | select(.annule == true)] | length' 2>/dev/null || echo 0)
  if [ "${deja_annules:-0}" -lt 3 ]; then
    local rid motifs=("Erreur de saisie du montant" "Paiement saisi en double" "Chèque revenu impayé") i2=0
    for rid in $(lecture /api/recus | jq -r '[.[]? | select(.annule != true)] | sort_by(.dateEmission) | reverse | .[0:3][].id' 2>/dev/null); do
      action "annulation d'un reçu" POST "/api/recus/$rid/annuler" "$(jq -nc --arg m "${motifs[$i2]}" '{motifAnnulation:$m}')" >/dev/null && MOD_CREES=$((MOD_CREES + 1))
      i2=$((i2 + 1))
    done
  fi
}

fin_depenses() {
  declare -A existe=()
  local k
  while IFS= read -r k; do existe["$k"]=1; done < <(lecture /api/depenses | jq -r '.[]?.referenceFacture // empty' 2>/dev/null)
  local cats=("Salaires et charges" "Fournitures scolaires" "Maintenance et réparations" "Eau et électricité" "Transport scolaire" "Événements et sorties" "Communication")
  local modes=(ESPECES VIREMENT MOBILE CHEQUE) i ref cat mode montant jours f desc justif did
  for ((i = 0; i < NB_DEPENSES; i++)); do
    ref=$(printf 'DEMO-FAC-%03d' $((i + 1)))
    choisir "${cats[@]}"; cat="$CH"; choisir "${modes[@]}"; mode="$CH"; choisir "${FOURNISSEURS[@]}"; f="$CH"
    if [ "$cat" = "Salaires et charges" ]; then alea 130; montant=$(( (250 + R * 5) * 1000 )); else alea 380; montant=$(( (5 + R) * 1000 )); fi
    alea 60; jours=$((0 - R - 1)); alea 100; justif=""; [ "$R" -lt 60 ] && justif="justificatifs/facture-$ref.pdf"
    desc="$cat — $f"
    [ -n "${existe[$ref]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
    if creer "dépense $ref" /api/depenses "$(jq -nc --arg c "${REF[categorie_depense:$cat]}" --arg m "${REF[mode_paiement:$mode]}" --argjson mt "$montant" --arg d "$(iso_decale "$jours")" --arg f "$f" --arg r "$ref" --arg j "$justif" --arg ds "$desc" \
        '{categorieDepenseId:$c,modePaiementId:$m,montant:$mt,dateDepense:$d,fournisseur:$f,referenceFacture:$r,description:$ds} + (if $j != "" then {cheminJustificatif:$j} else {} end)')"; then
      did="$ID"
      [ $((i % 9)) -eq 4 ] && action "annulation d'une dépense" POST "/api/depenses/$did/annuler" '{"motifAnnulation":"Facture saisie en double"}' >/dev/null
    fi
  done

  plan "Finances" "Finances › Paiements (tableau principal)" "Élèves avec échéanciers : SOLDÉS, PARTIELS, EN RETARD (30 % des échéances du 1er trimestre sont dépassées) et IMPAYÉS ; filtres statut / classe, pagination."
  plan "Finances" "Finances › Assigner des frais" "Assignation multi-périodes (3 trimestres d'un coup) ; refus d'un doublon (même élève, type, période) ; ~15 % d'élèves volontairement jamais assignés (onglet Assignations › « Jamais assigné uniquement »)." "comptable1"
  plan "Finances" "Finances › Enregistrer un paiement" "Paiement simple, paiement groupé (2 échéanciers), numéro de reçu unique, montant jamais supérieur au solde ; modes Espèces, Virement, Mobile Money, Chèque." "comptable1"
  plan "Finances" "Finances › Reçus" "Reçus numérotés DEMO-REC-xxxxx ; 3 reçus ANNULÉS avec motif (erreur de saisie, doublon, chèque impayé)." "comptable1"
  plan "Finances" "Finances › Réductions" "≈10 % des échéanciers ont une réduction de 20 % avec motif (bourse d'excellence, fratrie, enfant d'enseignant, situation sociale)." "comptable1"
  plan "Finances" "Finances › Dépenses" "$NB_DEPENSES dépenses sur 60 jours, 7 catégories, avec ou sans justificatif ; ~1 sur 9 ANNULÉE avec motif." "comptable1"
  plan "Paramètres" "Paramètres › Frais de scolarité" "6 types de frais, 4 périodes, 4 modes de paiement ; grille de tarifs généraux ET tarifs de scolarité par niveau de classe (20 000 en préscolaire à 65 000 en filière professionnelle)."
}
