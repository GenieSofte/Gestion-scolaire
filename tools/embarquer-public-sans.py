#!/usr/bin/env python3
"""Copie les 4 fichiers Public Sans depuis PLAN/prototype/fonts/ vers
src/GenieSoft.Client/GenieSoft.Client/Assets/Fonts/, en corrigeant au
passage un défaut de nommage des fichiers sources.

POURQUOI CE SCRIPT EXISTE (à lire avant de le supprimer ou de le
contourner par un simple `cp`) :

Les fichiers sources PublicSans-Medium.otf et PublicSans-SemiBold.otf
déclarent, comme le veut la convention OpenType pour les graisses non
RIBBI (Regular/Italic/Bold/BoldItalic), un nom de famille "legacy"
(table `name`, ID 1/2) distinct de celui des autres graisses :

    Regular.otf  -> name1 "Public Sans",         name2 "Regular"
    Bold.otf     -> name1 "Public Sans",         name2 "Bold"
    Medium.otf   -> name1 "Public Sans Medium",  name2 "Regular"   (avant patch)
    SemiBold.otf -> name1 "Public Sans SemiBold",name2 "Regular"   (avant patch)

Avalonia/Skia résout correctement le bon fichier par graisse (poids
OS/2 usWeightClass correct : 400/500/600/700), mais rapporte ce nom de
famille "legacy" via GlyphTypeface.FamilyName. Sans ce patch, une
demande de la graisse Medium ou SemiBold pour la famille "Public Sans"
renvoie un FamilyName de "Public Sans Medium" / "Public Sans SemiBold"
au lieu de "Public Sans" — ce qui fait échouer
TypographieTests.LesQuatreGraissesSontDistinctes
(src/GenieSoft.Client/GenieSoft.Client.Tests/TypographieTests.cs).

Ce script réécrit name1/name2 des deux fichiers concernés pour aligner
leur famille legacy sur "Public Sans" (sous-famille = le nom de la
graisse), exactement le schéma déjà utilisé par Bold.otf. Seuls ces
deux champs texte sont modifiés ; le contour CFF et les glyphes ne
sont pas touchés. Les fichiers sources dans PLAN/prototype/fonts/ ne
sont jamais modifiés — seule la copie embarquée dans le client l'est.

Si `Assets/Fonts/` est un jour régénéré par un simple `cp` depuis
PLAN/prototype/fonts/ au lieu de ce script, LesQuatreGraissesSontDistinctes
recommencera à échouer avec ce même symptôme.

Prérequis : `pip install fonttools` (bibliothèque déjà utilisée par le
brief de la tâche 2 pour le repli TTF de D5).

Usage :
    python3 tools/embarquer-public-sans.py
"""

from __future__ import annotations

import shutil
import sys
from pathlib import Path

try:
    from fontTools.ttLib import TTFont
except ImportError:
    sys.exit(
        "fontTools est requis pour ce script : pip install fonttools"
    )

REPO_ROOT = Path(__file__).resolve().parent.parent
SOURCE_DIR = REPO_ROOT / "PLAN" / "prototype" / "fonts"
DEST_DIR = (
    REPO_ROOT
    / "src"
    / "GenieSoft.Client"
    / "GenieSoft.Client"
    / "Assets"
    / "Fonts"
)

# platformID=3 (Windows), platEncID=1 (Unicode BMP), langID=0x409 (en-US) —
# seule plateforme présente dans ces fichiers.
_WINDOWS_PLATFORM = (3, 1, 0x409)

# Fichiers dont le nom de famille legacy est déjà correct ("Public Sans") :
# simple copie, aucune modification de la table `name`.
UNCHANGED_FILES = ("PublicSans-Regular.otf", "PublicSans-Bold.otf")

# Fichiers dont le nom de famille legacy doit être réaligné sur
# "Public Sans" (sous-famille = la graisse) : nom du fichier -> sous-famille.
RETAGGED_FILES = {
    "PublicSans-Medium.otf": "Medium",
    "PublicSans-SemiBold.otf": "SemiBold",
}


def copier_sans_modification(nom_fichier: str) -> None:
    shutil.copyfile(SOURCE_DIR / nom_fichier, DEST_DIR / nom_fichier)
    print(f"  copié tel quel      : {nom_fichier}")


def copier_avec_retagage(nom_fichier: str, sous_famille: str) -> None:
    police = TTFont(SOURCE_DIR / nom_fichier)
    table_noms = police["name"]
    platform_id, plat_enc_id, lang_id = _WINDOWS_PLATFORM
    table_noms.setName("Public Sans", 1, platform_id, plat_enc_id, lang_id)
    table_noms.setName(sous_famille, 2, platform_id, plat_enc_id, lang_id)
    police.save(DEST_DIR / nom_fichier)
    print(
        f"  copié et retagué    : {nom_fichier} "
        f"(name1/name2 -> \"Public Sans\" / \"{sous_famille}\")"
    )


def main() -> None:
    if not SOURCE_DIR.is_dir():
        sys.exit(f"Introuvable : {SOURCE_DIR}")

    DEST_DIR.mkdir(parents=True, exist_ok=True)

    print(f"Source : {SOURCE_DIR}")
    print(f"Destination : {DEST_DIR}")

    for nom_fichier in UNCHANGED_FILES:
        copier_sans_modification(nom_fichier)

    for nom_fichier, sous_famille in RETAGGED_FILES.items():
        copier_avec_retagage(nom_fichier, sous_famille)

    print("Terminé.")


if __name__ == "__main__":
    main()
