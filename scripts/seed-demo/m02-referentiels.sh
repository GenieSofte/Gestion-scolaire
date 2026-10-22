#!/usr/bin/env bash
# m02-referentiels.sh — listes de référence : statuts, motifs d'absence, types de
# documents / d'évaluation / de filière / d'incident / de sanction, filières.
# Chaque entrée est trouvée par son code (ou son nom) avant d'être créée.

# ref_assurer <préfixe> <chemin> <champ-clé> <valeur> <corps-json> : REF["préfixe:valeur"]
ref_assurer() {
  assurer "$1 $4" "$2" "$3" "$4" "$2" "$5"
  [ -n "$ID" ] && REF["$1:$4"]="$ID"
  return 0
}

module_referentiels() {
  local c

  for c in "ACTIF|Actif|true" "TRANSFERE|Transféré|false" "DIPLOME|Diplômé|false" "ABANDON|Abandon|false" "EXCLU|Exclu|false"; do
    IFS='|' read -r code lib actif <<<"$c"
    ref_assurer statut_eleve /api/statuts-eleves code "$code" "$(jq -nc --arg c "$code" --arg l "$lib" --argjson a "$actif" '{code:$c,libelle:$l,compteCommeActif:$a}')"
  done
  for c in "ACTIF|Actif" "CONGE|En congé" "DETACHE|Détaché" "RETRAITE|Retraité"; do
    IFS='|' read -r code lib <<<"$c"
    ref_assurer statut_ens /api/statuts-enseignants code "$code" "$(jq -nc --arg c "$code" --arg l "$lib" '{code:$c,libelle:$l}')"
  done
  for c in "MALADIE|Maladie" "DECES|Décès dans la famille" "FAMILLE|Raison familiale" "TRANSPORT|Problème de transport" "RDV_MEDICAL|Rendez-vous médical" "RELIGIEUX|Fête religieuse"; do
    IFS='|' read -r code lib <<<"$c"
    ref_assurer motif_absence /api/motifs-absence code "$code" "$(jq -nc --arg c "$code" --arg l "$lib" '{code:$c,libelle:$l}')"
  done
  for c in "Acte de naissance|true" "Certificat médical|true" "Photo d'identité|true" "Certificat de scolarité précédente|false" "Extrait de casier judiciaire|false"; do
    IFS='|' read -r nom obl <<<"$c"
    ref_assurer type_document /api/types-document nom "$nom" "$(jq -nc --arg n "$nom" --argjson o "$obl" '{nom:$n,obligatoire:$o}')"
  done
  for c in "DEV|Devoir surveillé" "CC|Contrôle continu" "INT|Interrogation" "TP|Travaux pratiques" "COMP|Composition" "EXA|Examen blanc"; do
    IFS='|' read -r code lib <<<"$c"
    ref_assurer type_eval /api/types-evaluation code "$code" "$(jq -nc --arg c "$code" --arg l "$lib" '{code:$c,libelle:$l}')"
  done
  for c in "GEN|Générale" "PRO|Professionnelle" "TECH|Technologique"; do
    IFS='|' read -r code nom <<<"$c"
    ref_assurer type_filiere /api/types-filieres code "$code" "$(jq -nc --arg c "$code" --arg n "$nom" '{code:$c,nom:$n}')"
  done
  # Filières : « nom|type ». Rattachées plus loin aux classes de lycée et de filière professionnelle.
  for c in "Sciences Économiques et Sociales|GEN" "Sciences Expérimentales|GEN" "Lettres et Philosophie|GEN" "Électrotechnique|PRO" "Comptabilité-Gestion|PRO" "Commerce et Vente|PRO" "Informatique de gestion|TECH"; do
    IFS='|' read -r nom tf <<<"$c"
    [ -z "${REF[type_filiere:$tf]:-}" ] && continue
    ref_assurer filiere /api/filieres nom "$nom" "$(jq -nc --arg n "$nom" --arg t "${REF[type_filiere:$tf]}" '{nom:$n,typeFiliereId:$t}')"
  done
  for c in "RETARD|Retards répétés" "BAGARRE|Bagarre" "TRICHERIE|Tricherie" "DEGRADATION|Dégradation de matériel" "INSOLENCE|Insolence envers un enseignant" "TELEPHONE|Usage du téléphone en classe"; do
    IFS='|' read -r code lib <<<"$c"
    ref_assurer type_incident /api/types-incident code "$code" "$(jq -nc --arg c "$code" --arg l "$lib" '{code:$c,libelle:$l}')"
  done
  for c in "AVERT|Avertissement" "RETENUE|Retenue" "TIG|Travail d'intérêt général" "EXCL_TEMP|Exclusion temporaire" "EXCL_DEF|Exclusion définitive"; do
    IFS='|' read -r code lib <<<"$c"
    ref_assurer type_sanction /api/types-sanction code "$code" "$(jq -nc --arg c "$code" --arg l "$lib" '{code:$c,libelle:$l}')"
  done

  plan "Paramètres" "Paramètres › Académique (référentiels)" "Statuts élèves (Actif, Transféré, Diplômé, Abandon, Exclu), statuts enseignants, motifs d'absence, types de documents, d'évaluation, de filières, d'incident et de sanction : chacun listé, modifiable, archivable."
  plan "Paramètres" "Paramètres › Académique › Filières" "7 filières réparties sur 3 types (Générale, Professionnelle, Technologique)."
}
