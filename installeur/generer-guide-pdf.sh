#!/usr/bin/env bash
# Produit installeur/Guide-utilisation-GenieSchool.pdf depuis le texte du guide affiché dans l'application
# (src/GenieSoft.Client/GenieSoft.Client/Aide/guide-utilisation.md). À relancer après chaque modification du guide, puis committer le
# PDF : l'installateur se construit sous Windows, sans pandoc. Prérequis : pandoc et Google Chrome (ou Chromium).
set -euo pipefail

racine="$(cd "$(dirname "$0")/.." && pwd)"
source="$racine/src/GenieSoft.Client/GenieSoft.Client/Aide/guide-utilisation.md"
polices="$racine/src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts"
marque="$racine/src/GenieSoft.Client/GenieSoft.Client/Assets/Marque/marque-couleur.png"
sortie="$racine/installeur/Guide-utilisation-GenieSchool.pdf"
travail="$(mktemp -d)"
trap 'rm -rf "$travail"' EXIT

chrome="$(command -v google-chrome || command -v chromium || command -v chromium-browser || true)"
[ -n "$chrome" ] || { echo "Google Chrome ou Chromium introuvable" >&2; exit 1; }

cat > "$travail/guide.css" <<CSS
@font-face { font-family: "Public Sans"; font-weight: 400; src: url("file://$polices/PublicSans-Regular.otf"); }
@font-face { font-family: "Public Sans"; font-weight: 500; src: url("file://$polices/PublicSans-Medium.otf"); }
@font-face { font-family: "Public Sans"; font-weight: 600; src: url("file://$polices/PublicSans-SemiBold.otf"); }
@font-face { font-family: "Public Sans"; font-weight: 700; src: url("file://$polices/PublicSans-Bold.otf"); }
@page { size: A4; margin: 18mm 18mm 20mm 18mm; }
body { font-family: "Public Sans", sans-serif; font-size: 10.5pt; line-height: 1.5; color: #12211B; }
header#title-block-header { text-align: center; padding: 45mm 0 0; break-after: page; }
div.abstract { text-align: left; margin: 22mm 8mm 0; color: #12211B; }
div.abstract div.abstract-title { display: none; }
header#title-block-header::before { content: ""; display: block; height: 22mm; margin-bottom: 14mm;
  background: url("file://$marque") center / contain no-repeat; }
h1.title { font-size: 26pt; font-weight: 700; color: #1E4636; margin: 0; }
p.subtitle { font-size: 12pt; color: #5A6B62; }
nav#TOC { break-after: page; }
nav#TOC::before { content: "Sommaire"; display: block; font-size: 16pt; font-weight: 700; color: #1E4636; margin-bottom: 6mm; }
nav#TOC ul { list-style: none; padding-left: 0; }
nav#TOC > ul > li { margin: 2.5mm 0; font-weight: 600; }
nav#TOC ul ul { padding-left: 6mm; font-weight: 400; }
nav#TOC ul ul li { margin: 0.8mm 0; }
nav#TOC a { color: #12211B; text-decoration: none; }
h2 { font-size: 16pt; color: #1E4636; border-bottom: 2px solid #D7E8DE; padding-bottom: 2mm; margin-top: 0; break-before: page; }
h3 { font-size: 12pt; color: #1E4636; margin: 6mm 0 2mm; break-after: avoid; }
p, li { orphans: 3; widows: 3; }
li { margin: 1mm 0; }
strong { font-weight: 600; }
CSS

# Page de titre : le « # » du texte et la présentation qui le suit ; les chapitres (« ## ») commencent après le sommaire.
titre="$(sed -n 's/^# //p' "$source" | head -1)"
{
  echo "---"
  echo "title: \"$titre\""
  echo "subtitle: \"Version du $(date +%d/%m/%Y)\""
  echo "lang: fr"
  echo "abstract: |"
  sed -n '/^# /,/^## /{/^#/d;s/^/  /;p}' "$source"
  echo "---"
  sed -n '/^## /,$p' "$source"
} > "$travail/corps.md"
# Espaces insécables de la typographie française : un « », un « : » ou un « ; » ne se retrouve jamais seul en début de ligne.
sed -i -e 's/« /«\xc2\xa0/g' -e 's/ »/\xc2\xa0»/g' -e 's/ \([:;?!]\)/\xc2\xa0\1/g' "$travail/corps.md"

pandoc "$travail/corps.md" --from markdown-auto_identifiers+gfm_auto_identifiers --to html5 --standalone --toc --toc-depth=3 \
  --css "$travail/guide.css" -o "$travail/guide.html"

"$chrome" --headless=new --disable-gpu --no-sandbox --allow-file-access-from-files --no-pdf-header-footer \
  --print-to-pdf="$sortie" "file://$travail/guide.html" 2>/dev/null

# Empreinte du texte d'origine (fins de ligne ignorées) : construire-installeur.ps1 prévient si le guide a changé depuis.
tr -d '\r' < "$source" | sha256sum | cut -d' ' -f1 > "${sortie%.pdf}.empreinte"

echo "Prêt : $sortie"
