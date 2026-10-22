#!/usr/bin/env bash
# rapport.sh — résumé affiché à l'écran et PLAN DE TEST écrit en Markdown : comptes
# de connexion, données créées par module, que vérifier écran par écran, anomalies.

declare -a COMPTES_DEMO=()   # « login|mot de passe|rôle|usage » (alimenté par le module utilisateurs)

afficher_resume() {
  local l n c e f d total_c=0 total_e=0 total_f=0 couleur
  printf '\n%s== Résumé ==%s\n' "$C_B" "$C_0"
  printf '  %-15s %8s %10s %8s %7s\n' module créés présents échecs durée
  for l in "${RAPPORT_MODULES[@]}"; do
    IFS='|' read -r n c e f d <<<"$l"
    couleur="$C_OK"; [ "$f" -gt 0 ] && couleur="$C_KO"
    printf '  %-15s %8d %10d %s%8d%s %6ds\n' "$n" "$c" "$e" "$couleur" "$f" "$C_0" "$d"
    total_c=$((total_c + c)); total_e=$((total_e + e)); total_f=$((total_f + f))
  done
  printf '  %-15s %8d %10d %8d %6ds   (%d appels Api)\n' "TOTAL" "$total_c" "$total_e" "$total_f" "$((SECONDS - DEBUT_GLOBAL))" "$NB_APPELS"
  if [ "${#EXEMPLES_ECHECS[@]}" -gt 0 ]; then
    printf '\n%sÉchecs (exemples) :%s\n' "$C_KO" "$C_0"
    local x; for x in "${EXEMPLES_ECHECS[@]}"; do printf '  - %s\n' "$x"; done
  fi
}

ecrire_plan_de_test() {   # ecrire_plan_de_test <fichier>
  local f="$1" l n c e fl d section ecran quoi compte vues=" " s
  mkdir -p "$(dirname "$f")"
  {
    printf '# Plan de test de la démonstration GénieSchool\n\n'
    printf 'Généré le %s par `scripts/seed-demo-complet.sh`.\n\n' "$(date '+%Y-%m-%d %H:%M')"
    printf '| | |\n|---|---|\n'
    printf '| Établissement | **%s** (`%s`) |\n' "$NOM_ECOLE" "$ETAB_ID"
    printf '| Api | `%s` |\n| Volume | %s (graine %s) |\n' "$API" "$VOLUME" "$GRAINE"
    printf '| Année courante | %s (1er trimestre en cours) — année précédente : %s |\n\n' "$LIB_COURANTE" "$LIB_PRECEDENTE"

    printf '## 1. Comptes de connexion\n\n'
    printf '> Dans le client : renseigner `EtablissementId` = `%s` dans `client.settings.json`, puis se connecter.\n\n' "$ETAB_ID"
    printf '| Compte | Mot de passe | Rôle | À utiliser pour |\n|---|---|---|---|\n'
    printf '| `%s` | `%s` | Administrateur | tout, y compris Paramètres, Utilisateurs, Journal d'"'"'audit |\n' "$ADMIN_USER" "$ADMIN_MDP"
    for l in "${COMPTES_DEMO[@]}"; do
      IFS='|' read -r n c e fl <<<"$l"
      printf '| `%s` | `%s` | %s | %s |\n' "$n" "$c" "$e" "$fl"
    done

    printf '\n## 2. Données créées\n\n| Module | Créés | Déjà présents | Échecs |\n|---|---:|---:|---:|\n'
    for l in "${RAPPORT_MODULES[@]}"; do
      IFS='|' read -r n c e fl d <<<"$l"
      printf '| %s | %s | %s | %s |\n' "$n" "$c" "$e" "$fl"
    done

    if [ "${#COUVERTURE[@]}" -gt 0 ]; then
      printf '\n### Volumes réels dans l'"'"'école\n\n| Ressource | Nombre |\n|---|---:|\n'
      for l in "${COUVERTURE[@]}"; do IFS='|' read -r n c e <<<"$l"; printf '| %s | %s |\n' "$n" "$c"; done
    fi

    printf '\n## 3. Que vérifier, écran par écran\n'
    for l in "${PLAN_TEST[@]}"; do
      IFS='|' read -r section _ _ _ <<<"$l"
      [[ "$vues" == *" $section; "* ]] && continue
      vues+="$section; "
      printf '\n### %s\n\n| Écran | Ce qui doit s'"'"'afficher | Compte |\n|---|---|---|\n' "$section"
      for s in "${PLAN_TEST[@]}"; do
        IFS='|' read -r sec ecran quoi compte <<<"$s"
        [ "$sec" = "$section" ] && printf '| %s | %s | `%s` |\n' "$ecran" "$quoi" "$compte"
      done
    done

    if [ -n "${MATRICE_DROITS:-}" ]; then
      printf '\n### Droits observés par rôle\n\n'
      printf 'Code HTTP renvoyé par l'"'"'Api à chaque compte pour la LISTE de chaque écran (✅ autorisé, ⛔ refusé). À comparer avec ce que le client affiche ou masque.\n\n'
      printf '%s' "$MATRICE_DROITS"
    fi

    printf '\n## 4. Anomalies rencontrées pendant le peuplement\n\n'
    if [ "${#EXEMPLES_ECHECS[@]}" -eq 0 ]; then printf 'Aucune.\n'
    else
      printf 'Chaque ligne est un refus de l'"'"'Api (règle métier, droit ou bug). Ils ne sont pas tous des défauts : voir le message.\n\n'
      local x; for x in "${EXEMPLES_ECHECS[@]}"; do printf -- '- %s\n' "$x"; done
    fi

    printf '\n## 5. Ce que le script ne peut pas peupler\n\n'
    printf -- '- **Synchronisation réelle client ↔ serveur** : elle se produit quand le client Avalonia pousse ses changements ; seuls des journaux et conflits d'"'"'exemple sont créés ici.\n'
    printf -- '- **Dashboard de contrôle** (suspension d'"'"'une école, validation des postes) : se teste dans le dashboard web.\n'
    printf -- '- **Fichiers réels** des documents d'"'"'élèves : seules les fiches (fourni / manquant) existent. Les documents des enseignants, eux, ont un vrai fichier.\n'
    printf -- '- **Mode hors ligne** : à tester en coupant l'"'"'Api pendant que le client tourne.\n'
  } > "$f"
}
