#!/usr/bin/env bash
# m16-documents.sh — dossiers administratifs des élèves (5 pièces par élève, ~82 %
# fournies) et documents officiels générés (certificats, cartes, attestations).
# Les fiches de pièces n'ont pas de fichier réel : seul l'état « fourni / manquant » et
# le chemin sont enregistrés (les documents des ENSEIGNANTS, eux, ont un vrai fichier).

module_documents() {
  if [ "${#ELEVE_IDS[@]}" -eq 0 ]; then
    echo "    ✗ aucun élève : lance d'abord « eleves »" >&2; MOD_ECHECS=$((MOD_ECHECS + 1)); return 1
  fi
  declare -A existe=()
  local k
  while IFS= read -r k; do existe["$k"]=1; done < <(lecture /api/documents-eleve | jq -r '.[]? | "\(.eleveId)|\(.typeDocumentId)"' 2>/dev/null)

  local types=("Acte de naissance" "Certificat médical" "Photo d'identité" "Certificat de scolarité précédente" "Extrait de casier judiciaire")
  local fichiers=("acte-naissance" "certificat-medical" "photo-identite" "certificat-scolarite" "extrait-casier")
  local limite=$(( ${#ELEVE_IDS[@]} < 150 ? ${#ELEVE_IDS[@]} : 150 ))      # 5 pièces × 150 élèves au plus
  local i t eid tid corps
  for ((i = 0; i < limite; i++)); do
    eid="${ELEVE_IDS[$i]}"
    for t in 0 1 2 3 4; do
      tid="${REF[type_document:${types[$t]}]:-}"; [ -z "$tid" ] && continue
      alea 100; local fourni=true; [ "$R" -ge 82 ] && fourni=false
      [ -n "${existe["$eid|$tid"]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
      corps=$(jq -nc --arg e "$eid" --arg t "$tid" --argjson f "$fourni" --arg c "documents/${ELEVE_MAT[$eid]}/${fichiers[$t]}.pdf" \
        '{eleveId:$e,typeDocumentId:$t,fourni:$f} + (if $f then {cheminFichier:$c} else {} end)')
      creer "pièce ${types[$t]}" /api/documents-eleve "$corps" >/dev/null
    done
    progres $((i + 1)) "$limite" "dossiers d'élèves"
  done

  # Documents générés : 3 types sur 18 élèves.
  declare -A gen=()
  while IFS= read -r k; do gen["$k"]=1; done < <(lecture /api/documents-generes | jq -r '.[]? | "\(.eleveId)|\(.typeDocument)"' 2>/dev/null)
  local doc docs=("Certificat de scolarité" "Carte scolaire" "Attestation d'inscription")
  for ((i = 0; i < 18 && i < ${#ELEVE_IDS[@]}; i++)); do
    eid="${ELEVE_IDS[$((i * 3))]:-}"; [ -z "$eid" ] && continue
    doc="${docs[$((i % 3))]}"
    [ -n "${gen["$eid|$doc"]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
    creer "document généré $doc" /api/documents-generes "$(jq -nc --arg e "$eid" --arg t "$doc" '{eleveId:$e,typeDocument:$t}')" >/dev/null
  done

  plan "Élèves" "Élèves › Fiche › Documents" "Dossier de 5 pièces (acte de naissance, certificat médical, photo, certificat de scolarité précédente, casier) : ~82 % fournies, le reste « Manquant » ; les 150 premiers élèves seulement (au-delà : aucun dossier)."
  plan "Documents" "Documents › Liste" "Documents générés (Certificat de scolarité, Carte scolaire, Attestation d'inscription) pour 18 élèves ; générer un nouveau document, le consulter, le supprimer."
  plan "Documents" "Certificat / Carte scolaire / Reçu" "Modèles d'impression avec nom de l'établissement, signataire (Abdou Sani, Directeur) et n° d'agrément issus de Paramètres › Identité."
}
