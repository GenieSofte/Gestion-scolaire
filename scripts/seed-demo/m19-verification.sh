#!/usr/bin/env bash
# m19-verification.sh — contrôle final, sans rien écrire :
#   1. COUVERTURE : chaque ressource attendue contient bien des données (sinon échec) ;
#   2. DROITS OBSERVÉS : ce que renvoie l'Api à chaque compte de démonstration pour une
#      série d'écrans (informatif : à comparer avec ce que le client affiche).

declare -a COUVERTURE=()     # « ressource|nombre|minimum attendu »
MATRICE_DROITS=""

module_verification() {
  local r min n ok=0 ko=0 l
  local attendus=(
    "eleves|30" "enseignants|5" "classes|5" "matieres|5" "niveaux-classes|5" "annees-scolaires|2" "periodes-notation|6"
    "inscriptions|20" "tuteurs|10" "eleves-tuteurs|10" "historique-scolaire|1" "documents-eleve|20" "documents-generes|3"
    "affectations-enseignants|10" "creneaux-edt|20" "coefficients-matiere|10" "presences|50" "motifs-absence|3"
    "alertes-absence|1" "autorisations-sortie|1" "incidents-disciplinaires|1" "sanctions|1"
    "evaluations|10" "notes|50" "bulletins|5" "gabarits-bulletin|4" "sessions-examen|1"
    "types-frais|3" "periodes-frais|3" "modes-paiement|3" "grilles-tarifaires|10" "echeanciers|20" "paiements|10" "recus|10"
    "categories-depense|3" "depenses|5" "stages|1" "utilisateurs|5" "roles|5" "appareils|2" "journaux-synchronisation|1" "journaux-conflit|1"
  )
  for l in "${attendus[@]}"; do
    IFS='|' read -r r min <<<"$l"
    n=$(lecture "/api/$r" | jq -r 'if type=="array" then length else 0 end' 2>/dev/null || echo 0)
    COUVERTURE+=("$r|$n|$min")
    if [ "${n:-0}" -ge "$min" ]; then ok=$((ok + 1))
    else ko=$((ko + 1)); HTTP="-"; REP="{\"erreur\":\"seulement ${n:-0}, au moins $min attendus\"}"; echec "ressource vide : $r"; fi
  done
  sous_etape "couverture : $ok ressource(s) peuplée(s) sur $((ok + ko))"
  [ "$ko" -eq 0 ] && MOD_EXISTANTS=$((MOD_EXISTANTS + ok))

  # ----- droits observés par rôle -----
  local comptes=("secretaire1:Secrétariat" "comptable1:Comptable" "vie.scolaire1:Vie scolaire" "enseignant1:Enseignant")
  local ecrans=("eleves:Élèves" "enseignants:Enseignants" "echeanciers:Finances" "depenses:Dépenses" "notes:Notes" "presences:Présences" "incidents-disciplinaires:Discipline" "utilisateurs:Utilisateurs" "journal-audit:Journal d'audit")
  local c login lib e chemin libe jeton code ligne
  MATRICE_DROITS=$'| Compte | '
  for e in "${ecrans[@]}"; do MATRICE_DROITS+="${e#*:} | "; done
  MATRICE_DROITS+=$'\n|---|'; for e in "${ecrans[@]}"; do MATRICE_DROITS+="---|"; done; MATRICE_DROITS+=$'\n'
  for c in "${comptes[@]}"; do
    login="${c%%:*}"; lib="${c#*:}"
    jeton=$(jeton_de "$login" "$MDP_DEMO")
    ligne="| \`$login\` ($lib) | "
    for e in "${ecrans[@]}"; do
      chemin="${e%%:*}"
      if [ -z "$jeton" ]; then code="—"
      else code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 30 -H "Authorization: Bearer $jeton" "$API/api/$chemin" 2>/dev/null); fi
      case "$code" in 200) code="✅ 200" ;; 403) code="⛔ 403" ;; esac
      ligne+="$code | "
    done
    MATRICE_DROITS+="$ligne"$'\n'
  done
}
