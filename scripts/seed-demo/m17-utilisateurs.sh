#!/usr/bin/env bash
# m17-utilisateurs.sh — un compte par rôle système pour tester la sécurité par rôle
# (Secrétariat, Comptable, Vie scolaire, Enseignant, second Administrateur) et un
# compte DÉSACTIVÉ. Le serveur GÉNÈRE le mot de passe à la création : le script se
# connecte avec ce mot de passe temporaire puis le remplace par un mot de passe connu
# (--mdp-demo), noté dans le plan de test.

# changer_mot_de_passe_de <login> <ancien> <nouveau> -> 0 si changé
changer_mot_de_passe_de() {
  local jeton code
  jeton=$(jeton_de "$1" "$2")
  [ -z "$jeton" ] && return 1
  code=$(curl -sS -o "$TMP/rep" -w '%{http_code}' --max-time 60 -X POST "$API/api/utilisateurs/moi/mot-de-passe" \
         -H "Authorization: Bearer $jeton" -H 'Content-Type: application/json' \
         -d "$(jq -nc --arg a "$2" --arg n "$3" '{motDePasseActuel:$a,nouveauMotDePasse:$n}')" 2>/dev/null) || code=000
  NB_APPELS=$((NB_APPELS + 1))
  [[ "$code" =~ ^2 ]]
}

module_utilisateurs() {
  local comptes=(
    "secretaire1|Aïcha Moussa|SECRETARIAT|Dossiers élèves, inscriptions, documents administratifs"
    "secretaire2|Hadiza Idrissa|SECRETARIAT|Second compte secrétariat"
    "comptable1|Souleymane Oumarou|COMPTABLE|Finances : frais, paiements, reçus, dépenses"
    "vie.scolaire1|Yahaya Garba|VIE_SCOLAIRE|Présences, absences, discipline, autorisations de sortie"
    "vie.scolaire2|Rakia Adamou|VIE_SCOLAIRE|Second compte vie scolaire"
    "enseignant1|Boubacar Sani|ENSEIGNANT|Notes, évaluations, présences de ses classes"
    "enseignant2|Fatima Chaibou|ENSEIGNANT|Second compte enseignant"
    "directeur.adjoint|Ali Moussa|ADMINISTRATEUR|Accès complet (second administrateur)"
    "ancien.surveillant|Idrissa Abdou|VIE_SCOLAIRE|Compte DÉSACTIVÉ : la connexion doit être refusée"
  )
  COMPTES_DEMO=()
  local ligne login nom role usage rid uid tmp existant ok
  for ligne in "${comptes[@]}"; do
    IFS='|' read -r login nom role usage <<<"$ligne"
    rid="${REF[role:$role]:-}"
    [ -z "$rid" ] && { echo "    ✗ rôle $role introuvable" >&2; MOD_ECHECS=$((MOD_ECHECS + 1)); continue; }
    existant=$(jq -r --arg l "$login" 'first(.[]? | select(.nomUtilisateur == $l) | "\(.id)\t\(.actif)") // empty' <<<"$(lecture /api/utilisateurs)" 2>/dev/null)
    ok=0
    if [ -z "$existant" ]; then
      if creer "utilisateur $login" /api/utilisateurs "$(jq -nc --arg l "$login" --arg n "$nom" --arg r "$rid" --arg e "$login@ecole-demo.ne" \
            '{nomUtilisateur:$l,nomComplet:$n,roleId:$r,telephone:"+227 90 00 00 00",email:$e}')"; then
        uid="$ID"; tmp=$(jq -r '.motDePasseTemporaire // empty' <<<"$REP" 2>/dev/null)
        if [ -n "$tmp" ] && changer_mot_de_passe_de "$login" "$tmp" "$MDP_DEMO"; then ok=1
        else echec "mot de passe initial de $login"; fi
      fi
    else
      uid="${existant%%$'\t'*}"; MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
      if [ -n "$(jeton_de "$login" "$MDP_DEMO")" ]; then ok=1
      elif [ "${existant##*$'\t'}" = "true" ] && appel POST "/api/utilisateurs/$uid/reinitialiser-mot-de-passe"; then
        tmp=$(jq -r '.motDePasseTemporaire // empty' <<<"$REP" 2>/dev/null)
        if [ -n "$tmp" ] && changer_mot_de_passe_de "$login" "$tmp" "$MDP_DEMO"; then ok=1; fi
      fi
    fi
    local lib_role
    case "$role" in
      SECRETARIAT) lib_role="Secrétariat" ;; COMPTABLE) lib_role="Comptable" ;; VIE_SCOLAIRE) lib_role="Vie scolaire" ;;
      ENSEIGNANT) lib_role="Enseignant" ;; *) lib_role="Administrateur" ;;
    esac
    if [ "$login" = "ancien.surveillant" ] && [ -n "${uid:-}" ]; then
      [ "${existant##*$'\t'}" != "false" ] && action "désactivation de $login" PUT "/api/utilisateurs/$uid/statut" '{"actif":false}' >/dev/null
      COMPTES_DEMO+=("$login|$MDP_DEMO|$lib_role (DÉSACTIVÉ)|$usage")
      continue
    fi
    if [ "$ok" = 1 ]; then COMPTES_DEMO+=("$login|$MDP_DEMO|$lib_role|$usage")
    else COMPTES_DEMO+=("$login|(inconnu)|$lib_role|$usage — mot de passe non positionné : Utilisateurs › Réinitialiser"); fi
  done

  plan "Utilisateurs" "Utilisateurs › Liste" "9 comptes + l'administrateur : un par rôle, plus un compte DÉSACTIVÉ (ancien.surveillant). Tester recherche, filtre, désactivation / réactivation, réinitialisation du mot de passe (le serveur le génère)."
  plan "Utilisateurs" "Sécurité par rôle" "Se connecter avec chaque compte et comparer les écrans visibles dans le client avec le tableau « Droits observés » plus bas (ce que l'Api autorise réellement à ce rôle) : un écran affiché alors que l'Api répond 403, ou masqué alors qu'elle répond 200, est une anomalie."
  plan "Utilisateurs" "Connexion (compte désactivé)" "Se connecter avec ancien.surveillant : la connexion doit être refusée." "ancien.surveillant"
}
