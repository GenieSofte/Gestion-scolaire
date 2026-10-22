#!/usr/bin/env bash
# m18-synchro.sh — de quoi voir à l'écran la partie « poste et synchronisation » :
# postes enregistrés avec différents états de licence, journal de synchronisations
# (réussies, échouée, en cours) et conflits de données à traiter.
#
# Le statut de licence d'un poste est décidé par l'OPÉRATEUR, via le dashboard de
# contrôle : ce module utilise donc la clé du dashboard (variable d'environnement
# CLE_DASH_APPAREILS, clé de développement par défaut).

module_synchro() {
  local noms=("Poste secrétariat" "Poste comptabilité" "Portable direction" "Tablette salle des profs")
  local types=("Desktop" "Desktop" "Desktop" "Tablette")
  declare -A connus=()
  local k
  while IFS= read -r k; do connus["$k"]=1; done < <(lecture /api/appareils | jq -r '.[]?.id // .[]?.appareilId' 2>/dev/null)
  local ids=() i aid
  for i in 0 1 2 3; do
    aid=$(guid_det "demo-appareil-$ETAB_ID-$i"); ids+=("$aid")
    if [ -n "${connus[$aid]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
    appel POST /api/appareils "$(jq -nc --arg a "$aid" --arg n "${noms[$i]}" --arg t "${types[$i]}" --arg e "$(printf '%s' "empreinte-demo-$i" | md5sum | cut -c1-32)" \
      '{appareilId:$a,nomAppareil:$n,typeAppareil:$t,empreinteMaterielle:$e}')" \
      && MOD_CREES=$((MOD_CREES + 1)) || echec "poste ${noms[$i]}"
  done

  # Licences : 2 postes autorisés, 1 refusé, 1 laissé « en attente » (via la clé du dashboard).
  local autoriser code
  for i in 0 1 2; do
    if [ "$i" -le 1 ]; then autoriser=true; else autoriser=false; fi
    code=$(curl -sS -o "$TMP/rep" -w '%{http_code}' --max-time 60 -X PUT "$API/api/appareils/${ids[$i]}/statut-licence/etablissement/$ETAB_ID" \
           -H "X-Cle-Dashboard-Appareils: $CLE_DASH_APPAREILS" -H 'Content-Type: application/json' \
           -d "{\"autoriser\":$autoriser,\"ciblerSecondaire\":false}" 2>/dev/null) || code=000
    NB_APPELS=$((NB_APPELS + 1))
    if [[ "$code" =~ ^2 ]]; then MOD_CREES=$((MOD_CREES + 1)); else REP=$(<"$TMP/rep"); HTTP=$code; echec "licence du poste ${noms[$i]}"; fi
  done

  # Journal de synchronisation : 2 réussies par poste autorisé, 1 échouée, 1 en cours.
  local nb_journaux; nb_journaux=$(lecture /api/journaux-synchronisation | jq 'length' 2>/dev/null || echo 0)
  if [ "${nb_journaux:-0}" -lt 5 ]; then
    local jid p
    for aid in "${ids[0]}" "${ids[0]}" "${ids[1]}" "${ids[1]}"; do
      if creer "début de synchronisation" /api/journaux-synchronisation/commencer "$(jq -nc --arg a "$aid" '{appareilId:$a}')"; then
        jid="$ID"; alea 60; p=$((R + 5))
        action "fin de synchronisation" POST "/api/journaux-synchronisation/$jid/terminer" "{\"enregistrementsPousses\":$p,\"enregistrementsTires\":$((p * 3))}" >/dev/null
      fi
    done
    if creer "synchronisation échouée" /api/journaux-synchronisation/commencer "$(jq -nc --arg a "${ids[1]}" '{appareilId:$a}')"; then
      action "échec de synchronisation" POST "/api/journaux-synchronisation/$ID/echouer" >/dev/null
    fi
    creer "synchronisation en cours" /api/journaux-synchronisation/commencer "$(jq -nc --arg a "${ids[0]}" '{appareilId:$a}')" >/dev/null
  else MOD_EXISTANTS=$((MOD_EXISTANTS + nb_journaux)); fi

  # Conflits de données (écran « Anomalies de synchronisation »).
  local nb_conflits; nb_conflits=$(lecture /api/journaux-conflit | jq '[.[]? | select((.donneesConflit // "") | contains("[DEMO]"))] | length' 2>/dev/null || echo 0)
  if [ "${nb_conflits:-0}" -lt 5 ]; then
    local tables=("eleve" "paiement" "note" "presence" "enseignant") cid dc
    for i in 0 1 2 3 4; do
      cid=$(guid_det "demo-conflit-$ETAB_ID-$i")
      # donnees_conflit est une colonne JSON : la charge doit être un JSON valide (donné sous forme de texte).
      dc=$(jq -nc --arg t "${tables[$i]}" '{marqueur:"[DEMO]",table:$t,champ:"date_modification",valeurPoste1:"2026-10-20T08:12:00Z",valeurPoste2:"2026-10-20T09:40:00Z",note:"Deux postes ont modifié le même enregistrement hors ligne"}')
      if creer "conflit de données" /api/journaux-conflit "$(jq -nc --arg t "${tables[$i]}" --arg r "$cid" --arg a "${ids[0]}" --arg b "${ids[1]}" --arg dc "$dc" \
          '{nomTable:$t,enregistrementId:$r,appareilSource1Id:$a,appareilSource2Id:$b,donneesConflit:$dc}')"; then
        case "$i" in 1) action "conflit en analyse" POST "/api/journaux-conflit/$ID/changer-statut" '{"nouveauStatut":1}' >/dev/null ;;
                     2) action "conflit en analyse" POST "/api/journaux-conflit/$ID/changer-statut" '{"nouveauStatut":1}' >/dev/null
                        action "conflit résolu" POST "/api/journaux-conflit/$ID/changer-statut" '{"nouveauStatut":2}' >/dev/null ;;
                     3) action "conflit ignoré" POST "/api/journaux-conflit/$ID/changer-statut" '{"nouveauStatut":3}' >/dev/null ;; esac   # 0 = reste « Détecté »
      fi
    done
  else MOD_EXISTANTS=$((MOD_EXISTANTS + nb_conflits)); fi

  plan "Synchronisation" "Paramètres › Compte et sécurité › Postes" "4 postes : 2 AUTORISÉS, 1 REFUSÉ, 1 EN ATTENTE (délai de grâce de 72 h)."
  plan "Synchronisation" "Anomalies de synchronisation" "5 conflits : Détecté (×2), En analyse, Résolu, Ignoré ; chacun avec les deux postes concernés ; le badge de la barre latérale compte les conflits non résolus."
  plan "Synchronisation" "Indicateur de synchronisation (pied de la barre latérale)" "Journal : synchronisations terminées, une ÉCHOUÉE, une EN COURS ; à comparer avec l'état réel du client."
  plan "Synchronisation" "Dashboard de contrôle (http://localhost:5200)" "Se connecter (operateur) : l'école apparaît avec ses postes ; autoriser / refuser un poste ; suspendre puis réactiver l'école (à tester À LA MAIN, le script ne suspend jamais une école)." "operateur"
}
