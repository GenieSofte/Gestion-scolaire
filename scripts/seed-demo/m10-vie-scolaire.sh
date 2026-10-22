#!/usr/bin/env bash
# m10-vie-scolaire.sh — le quotidien de la vie scolaire : alertes d'absence (issues des
# appels), autorisations de sortie, incidents disciplinaires et sanctions, chacun dans
# des états variés pour tester tout le cycle (signalé → traité, proposée → terminée...).

# Élèves actifs inscrits cette année (ELIGIBLES) — base de tous les tirages ci-dessous.
eleves_eligibles() {
  ELIGIBLES=()
  local id
  for id in "${ELEVE_IDS[@]}"; do
    [ "${ELEVE_ACTIF[$id]:-}" = "true" ] && [ -n "${INSCRIT_CLASSE["$id|$ANNEE_ID"]:-}" ] && ELIGIBLES+=("$id")
  done
}

module_vie_scolaire() {
  eleves_eligibles
  local nb=${#ELIGIBLES[@]}
  if [ "$nb" -eq 0 ]; then
    echo "    ✗ aucun élève inscrit : lance d'abord « inscriptions »" >&2; MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  local i id n eid cid corps k ids

  # ===== Alertes d'absence : les élèves les plus absents / en retard d'après les appels =====
  declare -A alerte_existe=()
  while IFS= read -r k; do alerte_existe["$k"]=1; done \
    < <(lecture /api/alertes-absence | jq -r '.[]? | "\(.eleveId)|\(.typeAlerte)"' 2>/dev/null)
  local presences; presences=$(lecture /api/presences)
  local type statut_alerte=0 nb_alertes=0 aid
  for type in 0 1; do      # 0 absences répétées (statut présence 1), 1 retards répétés (statut présence 2)
    local sp=$((type + 1))
    ids=$(jq -r --argjson s "$sp" '[.[]? | select(.statut == $s)] | group_by(.eleveId) | map({e:.[0].eleveId,n:length}) | sort_by(-.n)[:5][] | "\(.e)\t\(.n)"' <<<"$presences" 2>/dev/null)
    while IFS=$'\t' read -r eid n; do
      [ -z "$eid" ] && continue
      if [ -n "${alerte_existe["$eid|$type"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
      local msg; if [ "$type" = 0 ]; then msg="$n absence(s) enregistrée(s) sur la période d'appel"; else msg="$n retard(s) enregistré(s) sur la période d'appel"; fi
      if creer "alerte d'absence" /api/alertes-absence "$(jq -nc --arg e "$eid" --argjson t "$type" --argjson s "$n" --arg m "$msg" '{eleveId:$e,typeAlerte:$t,seuilAtteint:$s,message:$m}')"; then
        nb_alertes=$((nb_alertes + 1)); aid="$ID"
        case $((nb_alertes % 3)) in 1) action "alerte traitée" POST "/api/alertes-absence/$aid/changer-statut" '{"nouveauStatut":1}' >/dev/null ;;
                                    2) action "alerte ignorée" POST "/api/alertes-absence/$aid/changer-statut" '{"nouveauStatut":2}' >/dev/null ;; esac   # 0 = reste « Active »
      fi
    done <<<"$ids"
  done
  # Un cas de décrochage saisi à la main.
  eid="${ELIGIBLES[$((nb / 2))]}"
  if [ -z "${alerte_existe["$eid|2"]:-}" ]; then
    creer "alerte de décrochage" /api/alertes-absence "$(jq -nc --arg e "$eid" '{eleveId:$e,typeAlerte:2,message:"Baisse marquée de l assiduité et des résultats depuis 3 semaines"}')" >/dev/null
  fi

  # ===== Autorisations de sortie =====
  declare -A auto_existe=()
  while IFS= read -r k; do auto_existe["$k"]=1; done < <(lecture /api/autorisations-sortie | jq -r '.[]?.eleveId' 2>/dev/null)
  local motifs=("Rendez-vous médical" "Décès dans la famille" "Cérémonie religieuse" "Raison familiale" "Convocation administrative")
  local d
  for ((n = 0; n < 12; n++)); do
    eid="${ELIGIBLES[$(((n * 7 + 3) % nb))]}"
    choisir "${motifs[@]}"; local motif="$CH"
    alea 100; local consent=true; [ "$R" -ge 80 ] && consent=false
    telephone_aleatoire
    alea 20; d=$((R - 12))                           # de 12 jours dans le passé à 7 jours dans le futur
    choisir "Père" "Mère" "Oncle" "Tante" "Tuteur"; local qui="$CH"
    [ -n "${auto_existe[$eid]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
    if creer "autorisation de sortie" /api/autorisations-sortie "$(jq -nc --arg e "$eid" --arg d "$(iso_decale "$d")" --arg p "$qui de l'élève" --arg m "$motif" --arg t "$TEL" --argjson c "$consent" \
        '{eleveId:$e,date:$d,nomPersonneAutorisee:$p,heureDebut:"11:30:00",heureFin:"14:00:00",motif:$m,telephonePersonneAutorisee:$t,consentementParentPapier:$c}')"; then
      auto_existe["$eid"]=1
      case $((n % 4)) in 1) action "autorisation approuvée" POST "/api/autorisations-sortie/$ID/changer-statut" '{"nouveauStatut":1}' >/dev/null ;;
                         2) action "autorisation utilisée" POST "/api/autorisations-sortie/$ID/changer-statut" '{"nouveauStatut":1}' >/dev/null
                            action "autorisation utilisée" POST "/api/autorisations-sortie/$ID/changer-statut" '{"nouveauStatut":2}' >/dev/null ;;
                         3) action "autorisation expirée" POST "/api/autorisations-sortie/$ID/changer-statut" '{"nouveauStatut":3}' >/dev/null ;; esac    # 0 = reste « En attente »
    fi
  done

  # ===== Incidents disciplinaires et sanctions =====
  declare -A incident_existe=()
  while IFS= read -r k; do incident_existe["$k"]=1; done < <(lecture /api/incidents-disciplinaires | jq -r '.[]? | "\(.eleveId)|\(.typeIncidentId)|\(.date[0:10])"' 2>/dev/null)
  local types=(RETARD BAGARRE TRICHERIE DEGRADATION INSOLENCE TELEPHONE) lieux=("Cour de récréation" "Salle de classe" "Cantine" "Couloir" "Terrain de sport")
  local sanctions=(AVERT RETENUE TIG EXCL_TEMP EXCL_DEF) tcode gravite typeid iid sid ts dd df desc
  for ((n = 0; n < 16; n++)); do
    eid="${ELIGIBLES[$(((n * 11 + 5) % nb))]}"; cid="${INSCRIT_CLASSE["$eid|$ANNEE_ID"]}"
    tcode="${types[$((n % ${#types[@]}))]}"; typeid="${REF[type_incident:$tcode]:-}"
    alea 100; if [ "$R" -lt 40 ]; then gravite=0; elif [ "$R" -lt 75 ]; then gravite=1; elif [ "$R" -lt 93 ]; then gravite=2; else gravite=3; fi
    alea 25; dd=$((0 - R - 1)); choisir "${lieux[@]}"; local lieu="$CH"
    desc="[DEMO] Incident « $tcode » signalé par la vie scolaire."
    [ -z "$typeid" ] && continue
    if [ -n "${incident_existe["$eid|$typeid|$(jour_decale "$dd")"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
    if creer "incident disciplinaire" /api/incidents-disciplinaires "$(jq -nc --arg e "$eid" --arg t "$typeid" --arg d "$(iso_decale "$dd")" --arg c "$cid" --arg l "$lieu" --argjson g "$gravite" --arg ds "$desc" \
        '{eleveId:$e,typeIncidentId:$t,date:$d,classeId:$c,lieu:$l,gravite:$g,description:$ds}')"; then
      iid="$ID"
      case $((n % 4)) in 1) action "incident en cours" POST "/api/incidents-disciplinaires/$iid/changer-statut" '{"nouveauStatut":1}' >/dev/null ;;
                         2) action "incident traité" POST "/api/incidents-disciplinaires/$iid/changer-statut" '{"nouveauStatut":1}' >/dev/null
                            action "incident traité" POST "/api/incidents-disciplinaires/$iid/changer-statut" '{"nouveauStatut":2}' >/dev/null ;;
                         3) action "incident classé" POST "/api/incidents-disciplinaires/$iid/changer-statut" '{"nouveauStatut":3}' >/dev/null ;; esac
      # Sanction pour les incidents sérieux (gravité 2 ou 3) et un incident léger sur trois.
      if [ "$gravite" -ge 2 ] || [ $((n % 3)) -eq 0 ]; then
        ts="${sanctions[$((gravite < 2 ? gravite : gravite + 1))]}"
        dd=$((dd + 1)); df=$((dd + 2))
        if creer "sanction" /api/sanctions "$(jq -nc --arg i "$iid" --arg e "$eid" --arg t "${REF[type_sanction:$ts]:-}" --arg a "$(iso_decale "$dd")" --arg b "$(iso_decale "$df")" \
            '{incidentId:$i,eleveId:$e,typeSanctionId:$t,dateDebut:$a,dateFin:$b}')"; then
          sid="$ID"
          case $((n % 5)) in 1) action "sanction validée" POST "/api/sanctions/$sid/changer-statut" '{"nouveauStatut":1}' >/dev/null ;;
                             2) action "sanction validée" POST "/api/sanctions/$sid/changer-statut" '{"nouveauStatut":1}' >/dev/null
                                action "sanction en cours" POST "/api/sanctions/$sid/changer-statut" '{"nouveauStatut":2}' >/dev/null ;;
                             3) action "sanction validée" POST "/api/sanctions/$sid/changer-statut" '{"nouveauStatut":1}' >/dev/null
                                action "sanction en cours" POST "/api/sanctions/$sid/changer-statut" '{"nouveauStatut":2}' >/dev/null
                                action "sanction terminée" POST "/api/sanctions/$sid/changer-statut" '{"nouveauStatut":3}' >/dev/null ;;
                             4) action "sanction annulée" POST "/api/sanctions/$sid/changer-statut" '{"nouveauStatut":4,"motifAnnulation":"Sanction annulée après entretien avec la famille"}' >/dev/null ;; esac
        fi
      fi
    fi
  done

  plan "Vie scolaire" "Présences › Alertes d'absence" "Alertes d'absences répétées, de retards répétés et de décrochage ; certaines Actives, d'autres Traitées ou Ignorées."
  plan "Vie scolaire" "Autorisations de sortie" "12 autorisations (passées, du jour, à venir) : En attente, Approuvée, Utilisée, Expirée ; avec ou sans consentement papier des parents."
  plan "Vie scolaire" "Discipline › Incidents" "16 incidents de gravité variée (mineure à très grave) : Signalé, En cours de traitement, Traité, Classé sans suite."
  plan "Vie scolaire" "Discipline › Sanctions" "Sanctions liées aux incidents sérieux : Proposée, Validée, En cours, Terminée, ANNULÉE (avec motif)."
}
