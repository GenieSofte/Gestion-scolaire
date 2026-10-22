#!/usr/bin/env bash
# m01-parametres.sh — Paramètres de l'établissement : identité, règles académiques,
# cycles et types d'enseignement activés (sans cela, des modules entiers restent
# masqués dans le client : Stages, filière professionnelle, préscolaire...).

module_parametres() {
  local ville="Niamey" tel="+227 20 73 41 52"

  action "identité de l'établissement" PUT /api/etablissement/identite "$(jq -nc \
    --arg nom "$NOM_ECOLE" --arg ville "$ville" --arg tel "$tel" \
    '{nom:$nom,ville:$ville,region:"Niamey",telephone:$tel,email:"contact@ecole-demo.ne",logoUrl:null,
      nomSignataire:"Abdou Sani",fonctionSignataire:"Directeur",numeroAgrement:"AGR-NE-2026-0142"}')" \
    && MOD_CREES=$((MOD_CREES + 1))

  action "paramètres académiques" PUT /api/etablissement/parametres-academiques "$(jq -nc \
    '{seuilMoyennePassage:10,delaiJustificationAbsenceJours:5,capaciteMaxClasse:60,
      blocageBulletinSiImpaye:true,generationMatriculeAutomatique:true}')" \
    && MOD_CREES=$((MOD_CREES + 1))

  # Cycles : 0 Primaire, 1 Collège, 2 Lycée, 3 Préscolaire.
  local actifs c
  actifs=$(lecture /api/etablissement-cycles | jq -r '[.[]?.cycle] | join(" ")' 2>/dev/null)
  for c in 0 1 2 3; do
    if [[ " $actifs " == *" $c "* ]]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
    else creer "activation du cycle $c" /api/etablissement-cycles "{\"cycle\":$c}"; fi
  done
  # Types d'enseignement : 0 Général, 1 Professionnel.
  actifs=$(lecture /api/etablissement-types-enseignement | jq -r '[.[]?.typeEnseignement] | join(" ")' 2>/dev/null)
  for c in 0 1; do
    if [[ " $actifs " == *" $c "* ]]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
    else creer "activation du type d'enseignement $c" /api/etablissement-types-enseignement "{\"typeEnseignement\":$c}"; fi
  done

  plan "Paramètres" "Paramètres › Identité" "Nom, ville Niamey, téléphone, e-mail, signataire (Abdou Sani, Directeur) et n° d'agrément renseignés ; logo volontairement vide."
  plan "Paramètres" "Paramètres › Académique" "Seuil de passage 10, capacité max 60, délai de justification 5 j, blocage des bulletins impayés ACTIVÉ ; 4 cycles et 2 types d'enseignement actifs."
}
