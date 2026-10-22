#!/usr/bin/env bash
# lib.sh — socle commun du script de données de démonstration complet
# (scripts/seed-demo-complet.sh). Sourcé, jamais lancé seul.
#
# Principes :
#  - AUCUNE écriture SQL : tout passe par l'Api réelle, comme le client. Les
#    règles métier, les droits et le journal d'audit s'appliquent donc pour de bon.
#  - REJOUABLE : chaque donnée a une clé naturelle (code, matricule, nom...) ; on
#    relit l'existant avant de créer. Relancer le script ne duplique rien.
#  - TOLÉRANT : un échec dans un module est compté et rapporté, il n'arrête pas
#    les suivants (pas de « set -e »).
#  - REPRODUCTIBLE : les « hasards » sont semés (--graine) module par module.

# ---------- affichage ----------
if [ -t 1 ]; then
  C_OK=$'\e[32m'; C_KO=$'\e[31m'; C_DIM=$'\e[2m'; C_B=$'\e[1m'; C_0=$'\e[0m'
else
  C_OK=""; C_KO=""; C_DIM=""; C_B=""; C_0=""
fi
info() { printf '%s\n' "$*"; }
sous_etape() { printf '  %s\n' "$*"; }

# ---------- état global ----------
TOKEN=""
HTTP=0
REP=""
ID=""
NB_APPELS=0
RELOGIN=0
TMP=""
declare -A REF=()                 # id de référence par clé naturelle (ex. "matiere:MATH")
declare -a EXEMPLES_ECHECS=()     # détail des échecs pour le rapport
declare -a RAPPORT_MODULES=()     # « nom|créés|existants|échecs|secondes »
declare -a PLAN_TEST=()           # « section|écran|que vérifier|compte »
MOD_NOM=""; MOD_CREES=0; MOD_EXISTANTS=0; MOD_ECHECS=0; MOD_T0=0

GUID_RE='^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$'

# ---------- dates ----------
# Aujourd'hui (UTC) et décalages. Toutes les dates métier sont calculées à partir
# d'ici : le script reste cohérent quel que soit le jour où on le lance.
AUJOURDHUI=$(date -u +%Y-%m-%d)

jour_decale() {   # jour_decale <+N|-N> -> AAAA-MM-JJ
  date -u -d "$AUJOURDHUI $1 days" +%Y-%m-%d
}
iso() { printf '%sT00:00:00Z' "$1"; }                 # AAAA-MM-JJ -> ISO 8601 UTC
iso_decale() { iso "$(jour_decale "$1")"; }           # décalage -> ISO
# Jour ouvré (lun-ven) situé N jours ouvrés avant aujourd'hui.
jour_ouvre_avant() {  # jour_ouvre_avant <N> -> AAAA-MM-JJ
  local n="$1" d="$AUJOURDHUI" c=0 dow
  while [ "$c" -lt "$n" ]; do
    d=$(date -u -d "$d -1 day" +%Y-%m-%d)
    dow=$(date -u -d "$d" +%u)
    [ "$dow" -le 5 ] && c=$((c + 1))
  done
  printf '%s' "$d"
}

# ---------- hasard semé ----------
# Générateur congruentiel linéaire, calculé dans le shell COURANT. On n'utilise PAS
# $RANDOM : dans bash 5.x il est retiré au sort sans graine dès qu'il est lu dans une
# substitution $(...), ce qui ruinerait la reproductibilité (--graine).
# Convention : aucune de ces fonctions n'affiche rien ; elles posent R ou CH.
#   alea 10      -> R dans [0,10[
#   choisir a b  -> CH = un des éléments
#   proba 70     -> code retour 0 (vrai) 70 % du temps
SEMENCE=1
semer() { SEMENCE=$(( ($1 * 2654435761) % 2147483647 )); [ "$SEMENCE" -le 0 ] && SEMENCE=1; return 0; }
alea() {
  SEMENCE=$(( (SEMENCE * 1103515245 + 12345) & 2147483647 ))
  R=$(( (SEMENCE >> 8) % $1 ))
}
choisir() { local t=("$@"); alea "${#t[@]}"; CH="${t[$R]}"; }
proba() { alea 100; [ "$R" -lt "$1" ]; }
R=0; CH=""

# ---------- HTTP ----------
appel() {   # appel <MÉTHODE> <chemin> [corps-json]   -> HTTP, REP ; code retour 0 si 2xx
  local methode="$1" chemin="$2" corps="${3:-}" args
  args=(-sS --max-time 120 -o "$TMP/rep" -w '%{http_code}' -X "$methode" "$API$chemin"
        -H "Authorization: Bearer $TOKEN")
  [ -n "$corps" ] && args+=(-H 'Content-Type: application/json' --data-binary "$corps")
  HTTP=$(curl "${args[@]}" 2>"$TMP/err") || HTTP=000
  REP=$(<"$TMP/rep")
  NB_APPELS=$((NB_APPELS + 1))
  if [ "$HTTP" = 401 ] && [ "$RELOGIN" = 0 ]; then   # jeton expiré : une reconnexion, un seul essai
    RELOGIN=1
    if connecter >/dev/null 2>&1; then RELOGIN=0; appel "$@"; return; fi
    RELOGIN=0
  fi
  [[ "$HTTP" =~ ^2 ]]
}

lecture() {   # lecture <chemin> -> corps JSON sur stdout (lecture seule, sans comptage)
  curl -sS --max-time 120 -H "Authorization: Bearer $TOKEN" "$API$1" 2>/dev/null
}

msg_erreur() {
  local m
  m=$(jq -r '.erreur // .detail // .title // (.errors // empty | tostring) // empty' <<<"$REP" 2>/dev/null)
  [ -z "$m" ] && m="${REP:0:140}"
  printf '%s' "${m:0:170}"
}

echec() {   # echec <libellé de l'opération>   (lit HTTP / REP)
  MOD_ECHECS=$((MOD_ECHECS + 1))
  local ligne="$1 -> HTTP $HTTP : $(msg_erreur)"
  if [ "$MOD_ECHECS" -le 3 ]; then
    printf '    %s✗ %s%s\n' "$C_KO" "$ligne" "$C_0" >&2
    EXEMPLES_ECHECS+=("[$MOD_NOM] $ligne")
  fi
}

# creer <libellé> <chemin> <corps>   -> ID (l'id créé) ; 0 créé, 2 déjà existant (409), 1 échec
creer() {
  ID=""
  if appel POST "$2" "$3"; then
    ID=$(jq -r 'if type=="string" then . elif type=="object" then (.id // .Id // empty) else empty end' <<<"$REP" 2>/dev/null)
    MOD_CREES=$((MOD_CREES + 1))
    return 0
  fi
  if [ "$HTTP" = 409 ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); return 2; fi
  echec "$1"
  return 1
}

# action <libellé> <MÉTHODE> <chemin> [corps]   : transition d'état, sans id à récupérer
action() {
  if appel "$2" "$3" "${4:-}"; then return 0; fi
  echec "$1"; return 1
}

# trouver <chemin-liste> <champ> <valeur>  -> ID de l'élément dont .champ == valeur (vide si absent)
trouver() {
  jq -r --arg c "$2" --arg v "$3" 'first(.[] | select(.[$c] == $v) | .id) // empty' <<<"$(lecture "$1")" 2>/dev/null
}

# assurer <libellé> <chemin-liste> <champ> <valeur> <chemin-création> <corps>  -> ID (trouvé ou créé)
assurer() {
  ID=$(trouver "$2" "$3" "$4")
  if [ -n "$ID" ]; then MOD_EXISTANTS=$((MOD_EXISTANTS + 1)); return 0; fi
  creer "$1" "$5" "$6"
  local rc=$?
  if [ "$rc" = 2 ]; then ID=$(trouver "$2" "$3" "$4"); fi
  return 0
}

# jstr <texte> -> chaîne JSON échappée (avec guillemets)
jstr() { jq -Rn --arg s "$1" '$s'; }

# ---------- connexion ----------
connecter() {
  local rep
  rep=$(curl -sS --max-time 60 -X POST "$API/api/auth/login" -H 'Content-Type: application/json' \
        -d "$(jq -n --arg u "$ADMIN_USER" --arg p "$ADMIN_MDP" --arg e "$ETAB_ID" \
              '{nomUtilisateur:$u,motDePasse:$p,etablissementId:$e}')" 2>/dev/null)
  TOKEN=$(jq -r '.token // empty' <<<"$rep" 2>/dev/null)
  [ -n "$TOKEN" ]
}

# jeton_de <utilisateur> <mot de passe> -> jeton sur stdout (pour tester les droits d'un rôle)
jeton_de() {
  curl -sS --max-time 60 -X POST "$API/api/auth/login" -H 'Content-Type: application/json' \
    -d "$(jq -n --arg u "$1" --arg p "$2" --arg e "$ETAB_ID" '{nomUtilisateur:$u,motDePasse:$p,etablissementId:$e}')" 2>/dev/null \
    | jq -r '.token // empty'
}

# ---------- modules ----------
module_actif() {   # module_actif <nom>
  local nom="$1"
  if [ -n "$SEULEMENT" ]; then [[ ",$SEULEMENT," == *",$nom,"* ]] || return 1; fi
  if [ -n "$SANS" ]; then [[ ",$SANS," == *",$nom,"* ]] && return 1; fi
  return 0
}

module_debut() {   # module_debut <nom> <numéro>
  MOD_NOM="$1"; MOD_CREES=0; MOD_EXISTANTS=0; MOD_ECHECS=0; MOD_T0=$SECONDS
  semer $((GRAINE * 7919 + $2))  # hasard reproductible, indépendant des modules sautés
  printf '\n%s== %s ==%s\n' "$C_B" "$1" "$C_0"
}

module_fin() {
  local d=$((SECONDS - MOD_T0)) couleur="$C_OK"
  [ "$MOD_ECHECS" -gt 0 ] && couleur="$C_KO"
  RAPPORT_MODULES+=("$MOD_NOM|$MOD_CREES|$MOD_EXISTANTS|$MOD_ECHECS|$d")
  printf '  %s→ %d créé(s), %d déjà présent(s), %d échec(s)%s %s(%ds)%s\n' \
    "$couleur" "$MOD_CREES" "$MOD_EXISTANTS" "$MOD_ECHECS" "$C_0" "$C_DIM" "$d" "$C_0"
}

lancer_module() {   # lancer_module <numéro> <nom> <fonction>
  if ! module_actif "$2"; then printf '\n%s(module %s ignoré)%s\n' "$C_DIM" "$2" "$C_0"; return 0; fi
  module_debut "$2" "$1"
  charger_contexte
  "$3" || true
  module_fin
}

# plan <section> <écran> <que vérifier> [compte]   : ligne du plan de test final
plan() { PLAN_TEST+=("$1|$2|$3|${4:-admin}"); }

# progression sobre : progres <i> <total> <libellé> (une ligne tous les ~25 %)
progres() {
  local i="$1" n="$2" l="$3" pas
  pas=$(( n / 4 )); [ "$pas" -lt 1 ] && pas=1
  if [ $((i % pas)) -eq 0 ] || [ "$i" -eq "$n" ]; then sous_etape "${C_DIM}… $i/$n $l${C_0}"; fi
}
