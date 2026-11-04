#!/usr/bin/env bash
# epp-aigle.sh — modules du script scripts/seed-demo-epp-aigle.sh. Sourcé, jamais lancé seul.
#
# À la différence de seed-demo-complet.sh, ce script NE TOUCHE PAS au paramétrage : il lit l'année scolaire,
# les périodes, les niveaux, les filières, les statuts, les types d'évaluation, les frais et les tarifs que
# l'école a saisis dans Paramètres, et s'en sert tels quels. Il ne crée que des données de démonstration :
# classes (si l'année n'en a pas), matières et coefficients (si un niveau n'en a pas), formateurs, élèves,
# tuteurs, inscriptions, affectations, notes, bulletins, échéanciers, paiements et sessions d'examen.
# Si un élément du paramétrage manque, le module concerné s'arrête et dit quoi compléter.

# Lieux de la région de Dosso (données fictives).
LIEUX_AIGLE=(Dosso Dosso Dosso Gaya Dogondoutchi "Birni N'Gaouré" Loga Falmey Tibiri Niamey)
QUARTIERS_AIGLE=(Plateau Zongo "Sabon Gari" "Château d'eau" "Quartier administratif" Kofa Garkoua "Route de Gaya")

# Matières créées pour un niveau qui n'a encore aucun coefficient : « code|nom|coefficient ».
MATIERES_GENERALES_AIGLE=("FRA|Français|2" "ANG|Anglais|2" "MATH|Mathématiques|2" "ECM|Éducation civique et morale|1")
matieres_specialite() {   # matieres_specialite <nom de filière> -> lignes « code|nom|coefficient »
  local f; f=$(normaliser "$1")
  case "$f" in
    *COMPTA*)            printf '%s\n' "COMPTA|Comptabilité générale|4" "GESFIN|Gestion financière|3" "DROIT|Droit des affaires|2" ;;
    *SECRET*)            printf '%s\n' "TSEC|Techniques de secrétariat|4" "BURO|Bureautique|3" "CORR|Correspondance professionnelle|2" ;;
    *COMMERCE*|*VENTE*)  printf '%s\n' "TVENTE|Techniques de vente|4" "MKT|Marketing|3" "DROIT|Droit des affaires|2" ;;
    *COUTURE*)           printf '%s\n' "COUPE|Coupe et patronage|4" "MONT|Montage et finition|4" "DESMOD|Dessin de mode|2" ;;
    *MAINTEN*|*INFORMAT*) printf '%s\n' "MAINT|Maintenance des ordinateurs|4" "RESEAU|Réseaux informatiques|3" "ELECTRO|Électronique|2" ;;
    *)                   printf '%s\n' "TPRO|Pratique professionnelle|4" ;;
  esac
}

# Réductions de démonstration (règles d'EPP AIGLE) : rang de l'élève -> « pourcentage|motif ».
declare -A REDUCTIONS_AIGLE=(
  [2]="25|Orphelin – 25 %" [9]="25|Orphelin – 25 %" [17]="25|Orphelin – 25 %" [30]="25|Orphelin – 25 %"
  [5]="25|Situation de handicap – 25 %" [23]="25|Situation de handicap – 25 %"
  [12]="25|Enfant des FDS – 25 %" [36]="25|Enfant des FDS – 25 %" [44]="25|Enfant des FDS – 25 %"
  [7]="10|Professionnel – 10 %" [27]="10|Professionnel – 10 %" [40]="10|Professionnel – 10 %"
)

normaliser() { printf '%s' "$1" | iconv -f UTF-8 -t ASCII//TRANSLIT 2>/dev/null | tr 'a-z' 'A-Z' | tr -cd 'A-Z0-9'; }
ascii_min() { printf '%s' "$1" | iconv -f UTF-8 -t ASCII//TRANSLIT 2>/dev/null | tr 'A-Z' 'a-z' | tr -cd 'a-z0-9'; }
empreinte() { printf '%s' "$1" | md5sum | cut -c1-8; }   # 8 chiffres hexadécimaux stables

manque() {   # manque <message> : paramétrage incomplet, le module s'arrête
  printf '    %s✗ %s%s\n' "$C_KO" "$1" "$C_0" >&2
  EXEMPLES_ECHECS+=("[$MOD_NOM] $1")
  MOD_ECHECS=$((MOD_ECHECS + 1))
}

# ---------- relecture de l'existant (avant chaque module) ----------
ANNEE_ID=""; ANNEE_LIB=""; ANNEE_DEBUT=""; PERIODE_ID=""; PERIODE_NOM=""; PERIODE_DEBUT=""; PERIODE_FIN=""; TYPE_ENS=1
declare -a CLASSES=() ELEVES=() FORMATEURS=() NIVEAUX=()
declare -A NIVEAU_NOM=() NIVEAU_CYCLE=() NIVEAU_EXAMEN=() CLASSE_NOM=() CLASSE_NIVEAU=() CLASSE_PAR_NOM=()
declare -A ELEVE_PAR_MAT=() ELEVE_MAT=() ELEVE_CLASSE=() FORMATEUR_PAR_CODE=() INSCRITS=() MATIERES_NIVEAU=()

charger_contexte() {
  REF=(); CLASSES=(); ELEVES=(); FORMATEURS=(); NIVEAUX=()
  NIVEAU_NOM=(); NIVEAU_CYCLE=(); NIVEAU_EXAMEN=(); CLASSE_NOM=(); CLASSE_NIVEAU=(); CLASSE_PAR_NOM=()
  ELEVE_PAR_MAT=(); ELEVE_MAT=(); ELEVE_CLASSE=(); FORMATEUR_PAR_CODE=(); INSCRITS=(); MATIERES_NIVEAU=()
  local id a b c d

  # Année scolaire : celle qui contient aujourd'hui, sinon la plus récente.
  IFS=$'\t' read -r ANNEE_ID ANNEE_LIB ANNEE_DEBUT < <(lecture /api/annees-scolaires | jq -r --arg d "$AUJOURDHUI" \
    '(map(select(.dateDebut[0:10] <= $d and .dateFin[0:10] >= $d))[0] // (sort_by(.dateDebut) | last)) // empty
     | [.id, .libelle, .dateDebut[0:10]] | @tsv' 2>/dev/null)

  # Période de notation : celle « en cours », sinon celle qui contient aujourd'hui, sinon la première.
  IFS=$'\t' read -r PERIODE_ID PERIODE_NOM PERIODE_DEBUT PERIODE_FIN < <(lecture /api/periodes-notation | jq -r --arg a "$ANNEE_ID" --arg d "$AUJOURDHUI" \
    '[.[]? | select(.anneeScolaireId == $a)] | sort_by(.dateDebut)
     | (map(select(.enCours == true))[0] // map(select(.dateDebut[0:10] <= $d and .dateFin[0:10] >= $d))[0] // .[0]) // empty
     | [.id, .nom, .dateDebut[0:10], .dateFin[0:10]] | @tsv' 2>/dev/null)

  # Type d'enseignement des classes : professionnel s'il est activé.
  TYPE_ENS=$(lecture /api/etablissement-types-enseignement | jq -r 'if any(.[]?; .typeEnseignement == 1) then 1 else 0 end' 2>/dev/null)
  [ -z "$TYPE_ENS" ] && TYPE_ENS=1

  # Niveaux de l'école, triés par nom (ordre stable d'un lancement à l'autre).
  while IFS=$'\t' read -r id a b c; do
    NIVEAUX+=("$id"); NIVEAU_NOM[$id]="$a"; NIVEAU_CYCLE[$id]="$b"; NIVEAU_EXAMEN[$id]="$c"
  done < <(lecture /api/niveaux-classes | jq -r 'sort_by(.nom)[]? | [.id, .nom, .cycle, (.typeExamenAssocie // "")] | @tsv' 2>/dev/null)

  # Classes de l'année.
  while IFS=$'\t' read -r id a b; do
    CLASSES+=("$id"); CLASSE_NOM[$id]="$a"; CLASSE_NIVEAU[$id]="$b"; CLASSE_PAR_NOM["$a"]="$id"
  done < <(lecture /api/classes | jq -r --arg an "$ANNEE_ID" \
    '[.[]? | select(.anneeScolaireId == $an and .estSupprime != true)] | sort_by(.nom)[] | [.id, .nom, .niveauClasseId] | @tsv' 2>/dev/null)

  # Élèves et formateurs de la démonstration (reconnus à leur préfixe).
  while IFS=$'\t' read -r id a; do ELEVES+=("$id"); ELEVE_PAR_MAT["$a"]="$id"; ELEVE_MAT[$id]="$a"; done \
    < <(lecture /api/eleves | jq -r --arg p "$PREFIXE" '[.[]? | select((.numeroMatricule // "") | startswith($p))] | sort_by(.numeroMatricule)[] | [.id, .numeroMatricule] | @tsv' 2>/dev/null)
  while IFS=$'\t' read -r id a; do FORMATEURS+=("$id"); FORMATEUR_PAR_CODE["$a"]="$id"; done \
    < <(lecture /api/enseignants | jq -r '[.[]? | select((.codeEnseignant // "") | startswith("FORM-"))] | sort_by(.codeEnseignant)[] | [.id, .codeEnseignant] | @tsv' 2>/dev/null)

  # Inscriptions de l'année : classe de chaque élève, élèves de chaque classe.
  while IFS=$'\t' read -r id a; do ELEVE_CLASSE[$id]="$a"; INSCRITS[$a]+="$id "; done \
    < <(lecture /api/inscriptions | jq -r --arg an "$ANNEE_ID" '.[]? | select(.anneeScolaireId == $an) | [.eleveId, .classeId] | @tsv' 2>/dev/null)

  # Matières de chaque niveau = celles qui y ont un coefficient cette année.
  while IFS=$'\t' read -r a b; do MATIERES_NIVEAU[$b]+="$a "; done \
    < <(lecture /api/coefficients-matiere | jq -r --arg an "$ANNEE_ID" '.[]? | select(.anneeScolaireId == $an) | [.matiereId, .niveauClasseId] | @tsv' 2>/dev/null)
}

exiger_annee() {
  [ -n "$ANNEE_ID" ] && return 0
  manque "aucune année scolaire : créez-la dans Paramètres › Académique › Années scolaires, puis synchronisez le poste."
  return 1
}

# ---------- 1. classes, matières, coefficients ----------
# Type de filière d'un niveau : celui dont le code ou le nom ouvre le nom du niveau (« BAC PRO 1 » -> BAC PRO), le plus long gagne.
type_filiere_du_niveau() {   # type_filiere_du_niveau <nom du niveau> -> TYPE_FIL (id ou vide)
  local n id code nom k meilleur=0 c
  n=$(normaliser "$1"); TYPE_FIL=""
  while IFS=$'\t' read -r id code nom; do
    for c in "$(normaliser "$code")" "$(normaliser "$nom")"; do
      k=${#c}
      if [ "$k" -ge 2 ] && [ "$k" -gt "$meilleur" ] && [[ "$n" == "$c"* ]]; then meilleur=$k; TYPE_FIL="$id"; fi
    done
  done < <(lecture /api/types-filieres | jq -r '.[]? | [.id, (.code // ""), .nom] | @tsv' 2>/dev/null)
}

# matiere_assurer <code> <nom> -> ID : matière trouvée par son code ou son nom, sinon créée.
matiere_assurer() {
  ID=$(lecture /api/matieres | jq -r --arg c "$1" --arg n "$2" \
    'first(.[]? | select(.estSupprime != true and ((.code // "") == $c or (.nom | ascii_downcase) == ($n | ascii_downcase))) | .id) // empty' 2>/dev/null)
  if [ -n "$ID" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); return 0; fi
  creer "matière $2" /api/matieres "$(jq -nc --arg c "$1" --arg n "$2" '{code:$c,nom:$n}')"
}

module_structure() {
  exiger_annee || return 1
  [ "${#NIVEAUX[@]}" -eq 0 ] && { manque "aucun niveau : créez-les dans Paramètres › Académique › Niveaux et filières."; return 1; }

  # Une classe pour chaque niveau qui n'en a pas encore cette année ; les classes de l'école sont gardées telles quelles.
  local k=0 nid nom fils n fid fnom corps cid
  declare -A niveau_a_classe=()
  for cid in "${CLASSES[@]}"; do niveau_a_classe[${CLASSE_NIVEAU[$cid]}]=1; done
  MOD_EXISTANTS=$((MOD_EXISTANTS + ${#CLASSES[@]}))
  for nid in "${NIVEAUX[@]}"; do
    k=$((k + 1))   # rang du niveau : filière et salle restent les mêmes d'un lancement à l'autre
    [ -n "${niveau_a_classe[$nid]:-}" ] && continue
    nom="${NIVEAU_NOM[$nid]}"
    type_filiere_du_niveau "$nom"
    fid=""; fnom=""
    if [ -n "$TYPE_FIL" ]; then
      mapfile -t fils < <(lecture /api/filieres | jq -r --arg t "$TYPE_FIL" '[.[]? | select(.typeFiliereId == $t)] | sort_by(.nom)[] | [.id, .nom] | @tsv' 2>/dev/null)
      n=${#fils[@]}
      [ "$n" -gt 0 ] && IFS=$'\t' read -r fid fnom <<<"${fils[$(((k - 1) % n))]}"
    fi
    alea 6
    corps=$(jq -nc --arg n "$nom${fnom:+ $fnom}" --arg ni "$nid" --arg a "$ANNEE_ID" --argjson c "${NIVEAU_CYCLE[$nid]}" --argjson t "$TYPE_ENS" \
      --arg f "$fid" --arg s "Salle $k" --argjson cap $((25 + R)) \
      '{nom:$n,niveauClasseId:$ni,anneeScolaireId:$a,cycle:$c,typeEnseignement:$t,capacite:$cap,salle:$s} + (if $f != "" then {filiereId:$f} else {} end)')
    creer "classe $nom${fnom:+ $fnom}" /api/classes "$corps"
  done
  charger_contexte

  # Matières et coefficients : seulement pour un niveau qui n'a encore aucun coefficient cette année.
  local cid ligne code mnom coef filiere_nom
  declare -A niveau_fait=()
  for cid in "${CLASSES[@]}"; do
    nid="${CLASSE_NIVEAU[$cid]}"
    [ -n "${niveau_fait[$nid]:-}" ] && continue
    niveau_fait[$nid]=1
    if [ -n "${MATIERES_NIVEAU[$nid]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
    filiere_nom=$(lecture /api/classes | jq -r --arg c "$cid" 'first(.[]? | select(.id == $c) | .filiereId) // empty' 2>/dev/null)
    [ -n "$filiere_nom" ] && filiere_nom=$(lecture /api/filieres | jq -r --arg f "$filiere_nom" 'first(.[]? | select(.id == $f) | .nom) // empty' 2>/dev/null)
    while IFS= read -r ligne; do
      IFS='|' read -r code mnom coef <<<"$ligne"
      matiere_assurer "$code" "$mnom"
      [ -z "$ID" ] && continue
      creer "coefficient $code / ${NIVEAU_NOM[$nid]}" /api/coefficients-matiere "$(jq -nc --arg m "$ID" --arg n "$nid" --arg a "$ANNEE_ID" --argjson c "$coef" \
        '{matiereId:$m,niveauClasseId:$n,anneeScolaireId:$a,coefficient:$c}')"
    done < <(printf '%s\n' "${MATIERES_GENERALES_AIGLE[@]}"; matieres_specialite "$filiere_nom")
  done
}

# ---------- 2. formateurs ----------
# Matières enseignées dans les classes de l'année (ordre stable) : la répartition entre formateurs en découle.
matieres_utilisees() {
  MATIERES_UTILISEES=()
  local cid mid
  declare -A vu=()
  for cid in "${CLASSES[@]}"; do
    for mid in ${MATIERES_NIVEAU[${CLASSE_NIVEAU[$cid]}]:-}; do
      [ -n "${vu[$mid]:-}" ] && continue
      vu[$mid]=1; MATIERES_UTILISEES+=("$mid")
    done
  done
  NB_FORMATEURS=$(( (${#MATIERES_UTILISEES[@]} + 1) / 2 ))
  [ "$NB_FORMATEURS" -gt 12 ] && NB_FORMATEURS=12
  [ "$NB_FORMATEURS" -lt 1 ] && NB_FORMATEURS=1
}

module_formateurs() {
  exiger_annee || return 1
  matieres_utilisees
  [ "${#MATIERES_UTILISEES[@]}" -eq 0 ] && { manque "aucune matière avec coefficient : lancez d'abord le module « structure »."; return 1; }
  local statut i j code prenom nom sexe tel mids specialite qualif expe cni corps
  statut=$(lecture /api/statuts-enseignants | jq -r 'first(.[]? | select(.code == "ACTIF")) // first(.[]?) | .id // empty' 2>/dev/null)
  [ -z "$statut" ] && { manque "aucun statut d'enseignant : complétez Paramètres › Académique › Statuts des enseignants."; return 1; }

  for ((i = 0; i < NB_FORMATEURS; i++)); do
    code=$(printf 'FORM-%02d' $((i + 1)))
    # Tirages toujours faits, même si le formateur existe : la suite reste stable.
    nom_aleatoire; prenom="$NOM_PRENOM"; nom="$NOM_FAMILLE"; sexe="$NOM_SEXE"
    telephone_aleatoire; tel="$TEL"
    choisir "BTS" "Licence professionnelle" "Master" "DUT" "Brevet de technicien"; qualif="$CH"
    alea 18; expe=$((3 + R)); alea 90000000; cni=$(printf 'NE-%08d' $((10000000 + R)))
    [ -n "${FORMATEUR_PAR_CODE[$code]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
    mids="[]"
    for ((j = i; j < ${#MATIERES_UTILISEES[@]}; j += NB_FORMATEURS)); do
      mids=$(jq -c --arg m "${MATIERES_UTILISEES[$j]}" '. + [$m]' <<<"$mids")
    done
    specialite=$(lecture /api/matieres | jq -r --arg m "${MATIERES_UTILISEES[$i]}" 'first(.[]? | select(.id == $m) | .nom) // empty' 2>/dev/null)
    corps=$(jq -nc --arg p "$prenom" --arg n "$nom" --arg s "$statut" --arg c "$code" --arg sx "$sexe" --arg t "$tel" --arg q "$qualif" \
      --arg sp "$specialite" --arg e "$(ascii_min "$prenom").$(ascii_min "$nom")@demo-eppaigle.ne" --argjson m "$mids" --arg cni "$cni" --argjson x "$expe" \
      '{prenom:$p,nom:$n,statutEnseignantId:$s,codeEnseignant:$c,sexe:$sx,telephone:$t,qualification:$q,specialite:$sp,email:$e,matiereIds:$m,
        numeroCarteIdentite:$cni,anneesExperience:$x}')
    creer "formateur $code" /api/enseignants "$corps"
  done
}

# ---------- 3. élèves, tuteurs, inscriptions ----------
age_du_niveau() {   # age_du_niveau <nom du niveau> -> AGE : CAP 16 ans en 1re année, BEP 17, BAC PRO 18
  local n annee; n=$(normaliser "$1")
  annee=$(grep -o '[0-9]' <<<"$1" | tail -1); [ -z "$annee" ] && annee=1
  case "$n" in BAC*) AGE=$((17 + annee)) ;; BEP*) AGE=$((16 + annee)) ;; *) AGE=$((15 + annee)) ;; esac
  ANNEE_DANS_CYCLE=$annee
}

module_eleves() {
  exiger_annee || return 1
  local nb_cl=${#CLASSES[@]}
  [ "$nb_cl" -eq 0 ] && { manque "aucune classe : lancez d'abord le module « structure »."; return 1; }
  local statut; statut=$(lecture /api/statuts-eleves | jq -r 'first(.[]? | select(.code == "ACTIF" and .compteCommeActif)) // first(.[]? | select(.compteCommeActif)) | .id // empty' 2>/dev/null)
  [ -z "$statut" ] && { manque "aucun statut d'élève « actif » : complétez Paramètres › Académique › Statuts des élèves."; return 1; }

  declare -A tut_par_tel=() liens=()
  local k a
  while IFS=$'\t' read -r k a; do tut_par_tel["$a"]="$k"; done < <(lecture /api/tuteurs | jq -r '.[]? | [.id, .telephonePrincipal] | @tsv' 2>/dev/null)
  while IFS= read -r k; do liens["$k"]=1; done < <(lecture /api/eleves-tuteurs | jq -r '.[]? | "\(.eleveId)|\(.tuteurId)"' 2>/dev/null)

  local i mat cid niveau prenom nom sexe naiss lieu adresse eid tid tel prenom_t lien fam=0 nom_fam="" corps type
  for ((i = 0; i < NB_ELEVES; i++)); do
    mat=$(printf '%s%03d' "$PREFIXE" $((i + 1)))
    cid="${CLASSES[$((i % nb_cl))]}"
    niveau="${NIVEAU_NOM[${CLASSE_NIVEAU[$cid]}]:-}"
    age_du_niveau "$niveau"
    nom_aleatoire; prenom="$NOM_PRENOM"; nom="$NOM_FAMILLE"; sexe="$NOM_SEXE"
    if [ $((i % 6)) -eq 5 ]; then nom="$nom_fam"; else fam=$((fam + 1)); nom_fam="$nom"; fi   # un élève sur six a un frère ou une sœur à l'école
    alea 2; local an=$(( ${AUJOURDHUI:0:4} - AGE - R )); alea 12; local mo=$((R + 1)); alea 28
    naiss=$(printf '%04d-%02d-%02d' "$an" "$mo" $((R + 1)))
    choisir "${LIEUX_AIGLE[@]}"; lieu="$CH"
    choisir "${QUARTIERS_AIGLE[@]}"; adresse="Quartier $CH, Dosso"
    choisir "${PRENOMS_M[@]}" "${PRENOMS_F[@]}"; prenom_t="$CH"
    choisir Père Mère Oncle Tante Tuteur "Frère aîné"; lien="$CH"

    eid="${ELEVE_PAR_MAT[$mat]:-}"
    if [ -n "$eid" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
    else
      corps=$(jq -nc --arg m "$mat" --arg p "$prenom" --arg n "$nom" --arg d "$(iso "$naiss")" --arg s "$statut" --arg sx "$sexe" --arg l "$lieu" --arg a "$adresse" \
        '{numeroMatricule:$m,prenom:$p,nom:$n,dateNaissance:$d,statutEleveId:$s,sexe:$sx,lieuNaissance:$l,adresse:$a}')
      creer "élève $mat" /api/eleves "$corps" && { eid="$ID"; ELEVE_PAR_MAT[$mat]="$eid"; }
    fi
    [ -z "$eid" ] && continue

    # Tuteur payeur, partagé par la fratrie.
    tel=$(printf '+227 96%06d' $((100000 + fam * 37)))
    tid="${tut_par_tel[$tel]:-}"
    if [ -z "$tid" ]; then
      creer "tuteur de $mat" /api/tuteurs "$(jq -nc --arg p "$prenom_t" --arg n "$nom" --arg l "$lien" --arg t "$tel" \
        '{prenom:$p,nom:$n,lienParente:$l,telephonePrincipal:$t,estPayeur:true}')" && { tid="$ID"; tut_par_tel[$tel]="$tid"; }
    fi
    if [ -n "$tid" ] && [ -z "${liens["$eid|$tid"]:-}" ]; then
      creer "lien tuteur de $mat" /api/eleves-tuteurs "$(jq -nc --arg e "$eid" --arg t "$tid" '{eleveId:$e,tuteurId:$t,contactUrgence:true,ordrePriorite:1}')" \
        && liens["$eid|$tid"]=1
    fi

    # Inscription : nouvelle en 1re année, réinscription ensuite.
    if [ -n "${ELEVE_CLASSE[$eid]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1))
    else
      type=1; [ "$ANNEE_DANS_CYCLE" = 1 ] && type=0
      creer "inscription de $mat" /api/inscriptions "$(jq -nc --arg e "$eid" --arg a "$ANNEE_ID" --arg c "$cid" --argjson t "$type" \
        '{eleveId:$e,anneeScolaireId:$a,classeId:$c,typeInscription:$t}')"
    fi
    progres $((i + 1)) "$NB_ELEVES" "élèves"
  done
}

# ---------- 4. affectations des formateurs ----------
module_affectations() {
  exiger_annee || return 1
  matieres_utilisees
  [ "${#FORMATEURS[@]}" -eq 0 ] && { manque "aucun formateur : lancez d'abord le module « formateurs »."; return 1; }
  declare -A deja=() index_matiere=() a_principal=()
  local k a j
  while IFS=$'\t' read -r k a; do deja["$k"]=1; a_principal["$a"]=1; done \
    < <(lecture /api/affectations-enseignants | jq -r --arg an "$ANNEE_ID" '.[]? | select(.anneeScolaireId == $an) | ["\(.classeId)|\(.matiereId)", .classeId] | @tsv' 2>/dev/null)
  for ((j = 0; j < ${#MATIERES_UTILISEES[@]}; j++)); do index_matiere[${MATIERES_UTILISEES[$j]}]=$j; done
  declare -A coef=()
  while IFS=$'\t' read -r k a; do coef["$k"]="$a"; done \
    < <(lecture /api/coefficients-matiere | jq -r --arg an "$ANNEE_ID" '.[]? | select(.anneeScolaireId == $an) | ["\(.matiereId)|\(.niveauClasseId)", .coefficient] | @tsv' 2>/dev/null)

  local cid mid ens c h p code
  for cid in "${CLASSES[@]}"; do
    for mid in ${MATIERES_NIVEAU[${CLASSE_NIVEAU[$cid]}]:-}; do
      [ -n "${deja["$cid|$mid"]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
      code=$(printf 'FORM-%02d' $(( ${index_matiere[$mid]} % NB_FORMATEURS + 1 )))
      ens="${FORMATEUR_PAR_CODE[$code]:-${FORMATEURS[0]}}"
      c="${coef["$mid|${CLASSE_NIVEAU[$cid]}"]:-1}"; c="${c%%.*}"
      h=$((c + 1)); [ "$h" -gt 5 ] && h=5
      p=false; [ -z "${a_principal[$cid]:-}" ] && { p=true; a_principal[$cid]=1; }
      creer "affectation ${CLASSE_NOM[$cid]}" /api/affectations-enseignants "$(jq -nc --arg e "$ens" --arg c "$cid" --arg m "$mid" --arg a "$ANNEE_ID" \
        --argjson co "$c" --argjson h "$h" --argjson p "$p" '{enseignantId:$e,classeId:$c,matiereId:$m,anneeScolaireId:$a,coefficient:$co,heuresParSemaine:$h,professeurPrincipal:$p}')"
    done
  done
}

# ---------- 5. notes et bulletins ----------
notes_lot() {   # notes_lot <évaluationId> <élèves...> -> JSON : tous notés, 3 % d'absents, notes de 5 à 18,5
  local ev="$1" eid items="" v; shift
  for eid in "$@"; do
    alea 100
    if [ "$R" -lt 3 ]; then items+="${items:+,}{\"evaluationId\":\"$ev\",\"eleveId\":\"$eid\",\"valeur\":null,\"absent\":true}"; continue; fi
    alea 28; v="$((R / 2 + 5)).$((R % 2 * 5))"
    items+="${items:+,}{\"evaluationId\":\"$ev\",\"eleveId\":\"$eid\",\"valeur\":$v,\"absent\":false}"
  done
  printf '{"notes":[%s]}' "$items"
}

module_notes() {
  exiger_annee || return 1
  [ -z "$PERIODE_ID" ] && { manque "aucune période de notation pour $ANNEE_LIB : créez les trimestres ou semestres dans Paramètres › Académique › Années scolaires."; return 1; }
  local type_dev
  type_dev=$(lecture /api/types-evaluation | jq -r 'first(.[]? | select(.categorie == 1)) // first(.[]? | select(.code == "DEV")) // first(.[]?) | .id // empty' 2>/dev/null)
  [ -z "$type_dev" ] && { manque "aucun type d'évaluation : complétez Paramètres › Académique › Types d'évaluation."; return 1; }
  sous_etape "${C_DIM}période : $PERIODE_NOM ($PERIODE_DEBUT → $PERIODE_FIN)${C_0}"

  declare -A existe=() affect=()
  local k a
  while IFS=$'\t' read -r k a; do existe["$k"]="$a"; done \
    < <(lecture /api/evaluations | jq -r '.[]? | ["\(.classeId)|\(.matiereId)|\(.periodeId)|\(.nom)", .id] | @tsv' 2>/dev/null)
  while IFS=$'\t' read -r k a; do affect["$k"]="$a"; done \
    < <(lecture /api/affectations-enseignants | jq -r --arg an "$ANNEE_ID" '.[]? | select(.anneeScolaireId == $an) | ["\(.classeId)|\(.matiereId)", .enseignantId] | @tsv' 2>/dev/null)

  # Dates des devoirs : dans la période, jamais après aujourd'hui.
  local fin="$PERIODE_FIN"; [[ "$AUJOURDHUI" < "$fin" ]] && fin="$AUJOURDHUI"
  local d1 d2
  d1=$(date -u -d "$fin -20 days" +%Y-%m-%d); [[ "$d1" < "$PERIODE_DEBUT" ]] && d1="$PERIODE_DEBUT"
  d2=$(date -u -d "$fin -5 days" +%Y-%m-%d); [[ "$d2" < "$PERIODE_DEBUT" ]] && d2="$PERIODE_DEBUT"

  local cid mid ens nom date ev eleves nb_classes=0
  for cid in "${CLASSES[@]}"; do
    eleves="${INSCRITS[$cid]:-}"; [ -z "$eleves" ] && continue
    for mid in ${MATIERES_NIVEAU[${CLASSE_NIVEAU[$cid]}]:-}; do
      ens="${affect["$cid|$mid"]:-}"; [ -z "$ens" ] && continue
      for nom in "Devoir 1" "Devoir 2"; do
        if [ -n "${existe["$cid|$mid|$PERIODE_ID|$nom"]:-}" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
        date="$d1"; [ "$nom" = "Devoir 2" ] && date="$d2"
        creer "évaluation $nom de ${CLASSE_NOM[$cid]}" /api/evaluations "$(jq -nc --arg p "$PERIODE_ID" --arg c "$cid" --arg m "$mid" --arg e "$ens" --arg t "$type_dev" \
          --arg n "$nom" --arg d "$(iso "$date")" '{periodeId:$p,classeId:$c,matiereId:$m,enseignantId:$e,typeEvaluationId:$t,nom:$n,dateEvaluation:$d,noteMaximale:20,coefficient:1}')" || continue
        ev="$ID"
        # shellcheck disable=SC2086
        action "notes de $nom" POST /api/notes/lot "$(notes_lot "$ev" $eleves)" \
          && action "soumission de $nom" POST "/api/evaluations/$ev/soumettre" \
          && action "verrouillage de $nom" POST "/api/evaluations/$ev/valider"
      done
    done
    nb_classes=$((nb_classes + 1))
    progres "$nb_classes" "${#CLASSES[@]}" "classes notées"
  done

  # Synthèses puis bulletins de la période, classe par classe.
  for cid in "${CLASSES[@]}"; do
    [ -z "${INSCRITS[$cid]:-}" ] && continue
    if [ "$(lecture "/api/bulletins?classeId=$cid&periodeId=$PERIODE_ID" | jq 'length' 2>/dev/null || echo 0)" != 0 ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; fi
    action "synthèses de ${CLASSE_NOM[$cid]}" POST /api/syntheses-periode/generer "$(jq -nc --arg c "$cid" --arg p "$PERIODE_ID" '{classeId:$c,periodeId:$p}')" \
      && action "bulletins de ${CLASSE_NOM[$cid]}" POST /api/bulletins/generer "$(jq -nc --arg c "$cid" --arg p "$PERIODE_ID" '{classeId:$c,periodeId:$p}')" \
      && MOD_CREES=$((MOD_CREES + 1))
  done
}

# ---------- 6. frais, réductions, paiements ----------
# echeance_du_libelle <libellé du rythme> -> AAAA-MM-JJ. Un mois nommé : le 5 de ce mois ; « Semestre N » : 15 octobre puis
# 15 février ; « Trimestre N » ou « TN » : 15 octobre, 15 janvier, 15 avril ; sinon (Annuel, Inscription…) : 15 octobre.
echeance_du_libelle() {
  local l an=${ANNEE_DEBUT:0:4} n mois i
  l=$(normaliser "$1"); [ -z "$an" ] && an=${AUJOURDHUI:0:4}
  local noms=(JANVIER FEVRIER MARS AVRIL MAI JUIN JUILLET AOUT SEPTEMBRE OCTOBRE NOVEMBRE DECEMBRE)
  for i in "${!noms[@]}"; do
    if [[ "$l" == *"${noms[$i]}"* ]]; then
      mois=$((i + 1)); [ "$mois" -lt 9 ] && an=$((an + 1))
      printf '%04d-%02d-05' "$an" "$mois"; return
    fi
  done
  n=$(grep -o '[0-9]' <<<"$1" | head -1); [ -z "$n" ] && n=1
  case "$l" in
    *SEM*) date -u -d "$an-10-15 +$(( (n - 1) * 4 )) months" +%Y-%m-%d ;;
    *TRIM*|T[0-9]*|*" T"[0-9]*) date -u -d "$an-10-15 +$(( (n - 1) * 3 )) months" +%Y-%m-%d ;;
    *) printf '%s-10-15' "$an" ;;
  esac
}

module_finances() {
  exiger_annee || return 1
  [ "${#ELEVES[@]}" -eq 0 ] && { manque "aucun élève : lancez d'abord le module « eleves »."; return 1; }
  local grilles; grilles=$(lecture /api/grilles-tarifaires)
  [ "$(jq 'length' <<<"$grilles" 2>/dev/null || echo 0)" = 0 ] && { manque "aucun tarif : complétez Paramètres › Frais de scolarité › Tarifs."; return 1; }
  local modes; modes=$(lecture /api/modes-paiement | jq -c '[.[]? | select(.estArchive != true)]' 2>/dev/null)
  [ "$(jq 'length' <<<"$modes")" = 0 ] && { manque "aucun mode de paiement : complétez-les avant de relancer le module « finances »."; return 1; }

  # Échéance de chaque rythme de paiement, déduite de son libellé : « Semestre 2 », « Trimestre 3 », « Novembre »…
  declare -A echeance_periode=()
  local k a
  while IFS=$'\t' read -r k a; do echeance_periode[$k]=$(echeance_du_libelle "$a"); done \
    < <(lecture /api/periodes-frais | jq -r '.[]? | select(.estArchive != true) | [.id, "\(.libelle) \(.code // "")"] | @tsv' 2>/dev/null)

  # Type de frais qui reçoit les réductions : la scolarité, sinon le plus cher.
  local type_reduit
  type_reduit=$(lecture /api/types-frais | jq -r 'first(.[]? | select(.estArchive != true and (((.code // "") + .nom) | ascii_downcase | test("scol")))) | .id // empty' 2>/dev/null)
  [ -z "$type_reduit" ] && type_reduit=$(jq -r 'sort_by(.montant) | last | .typeFraisId // empty' <<<"$grilles")

  declare -A existe=()
  while IFS= read -r k; do existe["$k"]=1; done < <(lecture /api/echeanciers | jq -r '.[]? | "\(.eleveId)|\(.typeFraisId)|\(.periodeFraisId)"' 2>/dev/null)
  declare -A tarif=()

  local eid mat rang cid nid tf pf montant red pct motif echeance paires
  for eid in "${ELEVES[@]}"; do
    cid="${ELEVE_CLASSE[$eid]:-}"; [ -z "$cid" ] && continue
    nid="${CLASSE_NIVEAU[$cid]}"
    mat="${ELEVE_MAT[$eid]}"
    rang=$((10#${mat: -3} - 1))
    IFS='|' read -r pct motif <<<"${REDUCTIONS_AIGLE[$rang]:-0|}"
    # Couples (type, rythme) tarifés pour ce niveau ; le serveur donne le montant exact (tarif du niveau, sinon tarif général).
    paires=$(jq -r --arg n "$nid" --argjson t "$TYPE_ENS" '[.[]? | select(.typeEnseignement == $t and (.niveauClasseId == null or .niveauClasseId == $n)) | "\(.typeFraisId) \(.periodeFraisId)"] | unique[]' <<<"$grilles")
    while read -r tf pf; do
      [ -z "$tf" ] && continue
      [ -n "${existe["$eid|$tf|$pf"]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
      if [ -z "${tarif["$cid|$tf|$pf"]:-}" ]; then
        montant=$(lecture "/api/grilles-tarifaires/resoudre?typeFraisId=$tf&periodeFraisId=$pf&classeId=$cid"); montant="${montant%%.*}"
        [[ "$montant" =~ ^[0-9]+$ ]] || montant=0
        tarif["$cid|$tf|$pf"]=$montant
      fi
      montant="${tarif["$cid|$tf|$pf"]}"
      [ "$montant" -le 0 ] && continue
      red=0; [ "$tf" = "$type_reduit" ] && [ "$pct" -gt 0 ] && red=$((montant * pct / 100))
      echeance="${echeance_periode[$pf]:-$(echeance_du_libelle "")}"
      creer "frais de $mat" /api/echeanciers "$(jq -nc --arg e "$eid" --arg t "$tf" --arg p "$pf" --argjson m "$montant" --arg d "$(iso "$echeance")" \
        --argjson r "$red" --arg mo "$motif" '{eleveId:$e,typeFraisId:$t,periodeFraisId:$p,montantTotal:$m,echeance:$d,montantReduction:$r,motifReduction:(if $r > 0 then $mo else null end)}')" \
        && existe["$eid|$tf|$pf"]=1
    done <<<"$paires"
  done

  # Paiements des échéances déjà passées et jamais payées : 45 % soldées, 30 % partielles, 25 % impayées.
  # Le sort de chaque échéance vient d'une empreinte de son identifiant : une relance ne paie jamais un impayé prévu.
  local payes; payes=$(lecture /api/paiements | jq -c '[.[]?.echeancierId] | map({(.): true}) | add // {}' 2>/dev/null); [ -z "$payes" ] && payes='{}'
  local espece mobile id solde profil mode jours date num h
  espece=$(jq -r 'first(.[] | select(((.code // "") + .libelle) | ascii_downcase | test("esp"))) | .id // empty' <<<"$modes"); [ -z "$espece" ] && espece=$(jq -r '.[0].id' <<<"$modes")
  mobile=$(jq -r 'first(.[] | select(((.code // "") + .libelle) | ascii_downcase | test("mobile|money|nita|amana"))) | .id // empty' <<<"$modes"); [ -z "$mobile" ] && mobile="$espece"
  while IFS=$'\t' read -r id eid solde echeance; do
    [ -z "$id" ] && continue
    h=$(empreinte "$id"); profil=$((16#$h % 100))
    [ "$profil" -ge 75 ] && continue
    montant=$solde
    [ "$profil" -ge 45 ] && { montant=$(( solde * (40 + 16#${h:2:2} % 40) / 100 / 500 * 500 )); [ "$montant" -le 0 ] && montant=500; }
    mode="$espece"; [ $((16#${h:4:2} % 10)) -lt 3 ] && mode="$mobile"
    jours=$((16#${h:6:2} % 12))
    date=$(date -u -d "$echeance -$jours days" +%Y-%m-%d); [[ "$date" > "$AUJOURDHUI" ]] && date="$AUJOURDHUI"
    num="REC-${date//-/}0930$(printf '%02d' $((jours * 4)))-$(tr 'a-f' 'A-F' <<<"${h:0:6}")"
    creer "paiement" /api/paiements "$(jq -nc --arg e "$eid" --arg ec "$id" --argjson m "$montant" --arg d "$(iso "$date")" --arg mo "$mode" --arg nr "$num" \
      '{eleveId:$e,echeancierId:$ec,montant:$m,datePaiement:$d,modePaiementId:$mo,referenceTransaction:null,numeroRecu:$nr,motifRecu:"Frais de scolarité"}')"
  done < <(lecture /api/echeanciers | jq -r --arg d "$AUJOURDHUI" --argjson dp "$payes" --argjson demo "$(printf '%s\n' "${ELEVES[@]}" | jq -R . | jq -sc 'map({(.): true}) | add // {}')" \
      '.[]? | select($demo[.eleveId] and (.echeance // "9999")[0:10] <= $d and (.solde // 0) > 0 and (.montantPaye // 0) == 0 and ($dp[.id] | not))
       | [.id, .eleveId, (.solde | floor), .echeance[0:10]] | @tsv' 2>/dev/null)
}

# ---------- 7. examens ----------
module_examens() {
  exiger_annee || return 1
  declare -A sessions=() classes_par_type=()
  local k cid t
  while IFS= read -r k; do sessions[$k]=1; done < <(lecture /api/sessions-examen | jq -r --arg an "$ANNEE_ID" '.[]? | select(.anneeScolaireId == $an) | .type' 2>/dev/null)
  for cid in "${CLASSES[@]}"; do
    t="${NIVEAU_EXAMEN[${CLASSE_NIVEAU[$cid]}]:-}"
    [ -n "$t" ] && [ -n "${INSCRITS[$cid]:-}" ] && classes_par_type[$t]+="$cid "
  done
  if [ "${#classes_par_type[@]}" -eq 0 ]; then
    sous_etape "${C_DIM}aucun niveau n'est associé à un examen (CAP, BEP, BAC PRO) : pas de session créée.${C_0}"
    sous_etape "${C_DIM}Pour en avoir une, associez l'examen au niveau de fin de cycle dans Paramètres › Académique, puis relancez avec --seulement examens.${C_0}"
    return 0
  fi
  for t in "${!classes_par_type[@]}"; do
    [ -n "${sessions[$t]:-}" ] && { MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); continue; }
    # shellcheck disable=SC2086
    creer "session d'examen" /api/sessions-examen "$(jq -nc --argjson t "$t" --arg a "$ANNEE_ID" --argjson c "$(printf '%s\n' ${classes_par_type[$t]} | jq -R . | jq -sc .)" \
      '{type:$t,anneeScolaireId:$a,classeIds:$c}')"
  done
}
