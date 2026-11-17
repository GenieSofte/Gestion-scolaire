#!/usr/bin/env bash
# Produit les captures annotées du manuel illustré (installeur/manuel/captures/), puis le PDF (generer-manuel-pdf.py).
# Les écrans sont ceux du vrai logiciel, rendus sans fenêtre, sur une COPIE d'un poste de démonstration : jamais votre poste.
#
# 1re fois (ou après avoir rejoué scripts/seed-demo-complet.sh) : préparer le poste de démonstration depuis l'Api de dev :
#   installeur/generer-captures-manuel.sh --preparer --ecole <guid> --utilisateur <nom> --mot-de-passe <mdp>
# Ensuite, à chaque version du logiciel :
#   installeur/generer-captures-manuel.sh            (toutes les captures)
#   installeur/generer-captures-manuel.sh eleves-fiche (une seule)
# Un repère introuvable (écran modifié) fait échouer la capture : mettre à jour GuideCaptures/Scenarios.cs et le manuel.
set -euo pipefail
racine="$(cd "$(dirname "$0")/.." && pwd)"
projet="$racine/src/GenieSoft.Client/GenieSoft.Client.GuideCaptures"
poste="${GENIESOFT_POSTE_DEMO:-$HOME/.cache/geniesoft-poste-demo}"

# -m:1 : moins de mémoire (MSB4166 sur une machine chargée). Un client compilé sans ses écrans (DLL d'environ 6 Mo) : voir DOCUMENTATION.md.
dotnet build -m:1 -v q "$projet" >/dev/null

if [ "${1:-}" = "--preparer" ]; then
  shift
  exec dotnet run --no-build --project "$projet" -- --preparer "$poste" --serveur "${GENIESOFT_API:-http://localhost:5139}" "$@"
fi

dotnet run --no-build --project "$projet" -- "$racine/installeur/manuel/captures" --poste "$poste" "$@"
python3 "$racine/installeur/generer-manuel-pdf.py"
