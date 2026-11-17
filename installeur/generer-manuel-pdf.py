#!/usr/bin/env python3
"""Produit installeur/Manuel-utilisateur-GenieSchool.pdf depuis installeur/manuel/manuel-utilisateur.md et ses captures
(installeur/generer-captures-manuel.sh). Prérequis : python3-markdown et Google Chrome (ou Chromium). Pas de pandoc.

Syntaxe propre au manuel : un bloc « ::: {.classe} … ::: » devient un encadré (objectif, resultat, bonne-pratique, erreur, conseil,
fiche) ; « ![légende](image){.zoom} » affiche un zoom plus petit, centré."""
import datetime
import html
import pathlib
import re
import shutil
import subprocess
import sys

import markdown

racine = pathlib.Path(__file__).resolve().parent.parent
source = racine / "installeur/manuel/manuel-utilisateur.md"
polices = racine / "src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts"
marque = racine / "src/GenieSoft.Client/GenieSoft.Client/Assets/Marque/marque-couleur.png"
sortie = racine / "installeur/Manuel-utilisateur-GenieSchool.pdf"

chrome = next((c for c in ("google-chrome", "chromium", "chromium-browser") if shutil.which(c)), None)
if chrome is None:
    sys.exit("Google Chrome ou Chromium introuvable")

texte = source.read_text(encoding="utf-8")
entete, corps = re.match(r"^---\n(.*?)\n---\n(.*)$", texte, re.S).groups()
meta = dict(re.findall(r'^(\w+):\s*"(.*)"$', entete, re.M))
corps = re.sub(r"<!--.*?-->", "", corps, flags=re.S)

# Encadrés « ::: {.classe} » → <div class="classe" markdown="1">, lus par md_in_html.
corps = re.sub(r"^::: \{\.([\w-]+)\}\s*$", r'<div class="\1" markdown="1">', corps, flags=re.M)
corps = re.sub(r"^:::\s*$", "</div>", corps, flags=re.M)
# Toute capture devient une figure avec sa légende.
corps = re.sub(r"^!\[([^\]]*)\]\(([^)]+)\)(\{\.zoom\})?\s*$",
               lambda m: f'<figure class="{"zoom" if m[3] else "ecran"}"><img src="{m[2]}" alt="{html.escape(m[1])}">'
                         f"<figcaption>{html.escape(m[1])}</figcaption></figure>",
               corps, flags=re.M)
# Typographie française : espace insécable avant « : ; ? ! » et à l'intérieur des guillemets.
corps = re.sub(r" ([:;?!»])", " \\1", corps)
corps = corps.replace("« ", "« ")

md = markdown.Markdown(extensions=["tables", "md_in_html", "toc", "attr_list"],
                       extension_configs={"toc": {"toc_depth": "2-3", "permalink": False}})
contenu = md.convert(corps)
# Colonne « N° » des légendes : le numéro devient une pastille identique à celle des captures.
contenu = re.sub(r'<td style="text-align: center;">(\d+)</td>', r'<td class="num"><span>\1</span></td>', contenu)

css = f"""
@font-face {{ font-family: "Public Sans"; font-weight: 400; src: url("file://{polices}/PublicSans-Regular.otf"); }}
@font-face {{ font-family: "Public Sans"; font-weight: 600; src: url("file://{polices}/PublicSans-SemiBold.otf"); }}
@font-face {{ font-family: "Public Sans"; font-weight: 700; src: url("file://{polices}/PublicSans-Bold.otf"); }}
@page {{ size: A4; margin: 16mm 15mm 18mm; }}
:root {{ --ink:#12211B; --muted:#5A6B62; --sage:#2D6A4F; --sage7:#1E4636; --tint:#EAF2ED; --tint2:#D7E8DE;
         --honey:#D9A43B; --honeyTint:#FBF3E0; --honeyInk:#5C4415; --danger:#9B2C2C; --dangerTint:#F7E9E9;
         --info:#2B5F8A; --infoTint:#E8EFF5; --line:#E5E2D9; }}
body {{ font-family: "Public Sans", sans-serif; font-size: 10.2pt; line-height: 1.5; color: var(--ink); }}
.couverture {{ height: 250mm; display: flex; flex-direction: column; justify-content: center; text-align: center; break-after: page; }}
.couverture img {{ height: 24mm; margin: 0 auto 14mm; }}
.couverture h1 {{ font-size: 28pt; color: var(--sage7); margin: 0; }}
.couverture p {{ color: var(--muted); font-size: 12pt; margin: 3mm 0; }}
.sommaire {{ break-after: page; }}
.sommaire h1 {{ font-size: 18pt; color: var(--sage7); }}
.sommaire ul {{ list-style: none; padding-left: 0; }}
.sommaire > div > ul > li {{ margin: 3mm 0; font-weight: 700; }}
.sommaire ul ul {{ padding-left: 7mm; font-weight: 400; }}
.sommaire a {{ color: var(--ink); text-decoration: none; }}
h2 {{ break-before: page; font-size: 20pt; color: #fff; background: var(--sage7); padding: 5mm 6mm; border-radius: 3mm; margin: 0 0 6mm; }}
h3 {{ break-before: page; font-size: 15pt; color: var(--sage7); border-bottom: 2px solid var(--tint2); padding-bottom: 2mm; margin: 0 0 3mm; }}
h2 + h3 {{ break-before: avoid; }}
strong {{ font-weight: 600; }}
figure {{ margin: 4mm 0 5mm; break-inside: avoid; }}
figure.ecran img {{ width: 100%; border-radius: 2mm; border: 1px solid var(--line); box-shadow: 0 1.5mm 4mm rgba(18,33,27,.12); }}
figure.zoom {{ text-align: center; }}
figure.zoom img {{ max-width: 78%; border-radius: 2mm; border: 2px solid var(--honey); }}
figcaption {{ font-size: 8.5pt; color: var(--muted); text-align: center; margin-top: 1.5mm; }}
table {{ width: 100%; border-collapse: collapse; margin: 3mm 0 5mm; font-size: 9.4pt; }}
th {{ background: var(--tint); color: var(--sage7); text-align: left; padding: 2mm 2.5mm; }}
td {{ padding: 2mm 2.5mm; border-bottom: 1px solid var(--line); vertical-align: top; }}
tr {{ break-inside: avoid; }}
td.num {{ width: 9mm; text-align: center; }}
td.num span {{ display: inline-block; width: 6mm; height: 6mm; line-height: 6mm; border-radius: 50%; background: var(--sage7);
               color: #fff; font-weight: 700; font-size: 8.5pt; }}
div.fiche {{ font-size: 9pt; color: var(--honeyInk); background: var(--honeyTint); display: inline-block; padding: 1mm 3mm;
             border-radius: 10mm; margin-bottom: 2mm; }}
div.fiche p {{ margin: 0; }}
div.objectif, div.resultat, div.bonne-pratique, div.erreur, div.conseil {{ border-radius: 2mm;
             padding: 2.5mm 4mm; margin: 3mm 0; break-inside: avoid; }}
div.objectif {{ background: var(--tint); font-size: 10.8pt; }}
div.objectif::before {{ content: "Objectif"; display: block; font-weight: 700; color: var(--sage7); font-size: 8.5pt;
             text-transform: uppercase; letter-spacing: .06em; }}
div.resultat {{ background: #F3F8F5; }}
div.bonne-pratique {{ background: var(--infoTint); }}
div.erreur {{ background: var(--dangerTint); }}
div.conseil {{ background: var(--honeyTint); }}
div p {{ margin: 1mm 0; }}
div ul {{ margin: 1mm 0; padding-left: 5mm; }}
"""

page = f"""<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>{html.escape(meta["title"])}</title>
<style>{css}</style></head><body>
<section class="couverture"><img src="file://{marque}" alt="GénieSchool"><h1>{html.escape(meta["title"])}</h1>
<p>{html.escape(meta["subtitle"])}</p><p>Version du {datetime.date.today():%d/%m/%Y}</p></section>
<nav class="sommaire"><h1>Sommaire</h1>{md.toc}</nav>
{contenu}
</body></html>"""

# Les images sont relatives au manuel : la page est écrite à côté de lui le temps de l'impression.
fichier = source.parent / ".manuel-impression.html"
fichier.write_text(page, encoding="utf-8")
try:
    subprocess.run([chrome, "--headless=new", "--disable-gpu", "--no-sandbox", "--allow-file-access-from-files",
                    "--no-pdf-header-footer", f"--print-to-pdf={sortie}", fichier.as_uri()],
                   check=True, stderr=subprocess.DEVNULL, timeout=300)
finally:
    fichier.unlink(missing_ok=True)
print(f"Prêt : {sortie}")
