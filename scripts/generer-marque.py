#!/usr/bin/env python3
"""Génère tous les fichiers de marque GénieSchool depuis PLAN/Logo/genieschool.png.

Relancer après tout changement du logo source :  python3 scripts/generer-marque.py
Nécessite Pillow (pip install pillow). Les fichiers produits sont versionnés : ce script n'est
pas exécuté par la compilation.

Fichiers produits
- marque-couleur.png   : le logo d'origine, recadré en carré (fonds clairs).
- marque-inversee.png  : vert foncé -> blanc cassé #FBFAF7, jaune conservé (fonds verts ou sombres).
- icone-application.png / .ico / favicon / Android : marque en couleur sur une pastille claire arrondie,
  car une icône de fenêtre ou d'onglet est posée sur un fond inconnu (barre des tâches claire ou sombre).
"""
from pathlib import Path
from PIL import Image, ImageDraw

RACINE = Path(__file__).resolve().parent.parent
SOURCE = RACINE / "PLAN" / "Logo" / "genieschool.png"
PAPIER = (0xFB, 0xFA, 0xF7, 255)

CLIENT = RACINE / "src" / "GenieSoft.Client"
MARQUE = CLIENT / "GenieSoft.Client" / "Assets" / "Marque"
DESKTOP = CLIENT / "GenieSoft.Client.Desktop"
NAVIGATEUR = CLIENT / "GenieSoft.Client.Browser" / "wwwroot"
ANDROID = CLIENT / "GenieSoft.Client.Android"
WEB = RACINE / "dashboard-controle" / "DashboardControle.Web" / "wwwroot" / "img"


def marque_carree() -> Image.Image:
    """Recadre le dessin visible (la source a de larges marges inégales) dans un carré à marge fixe."""
    source = Image.open(SOURCE).convert("RGBA")
    visible = source.getchannel("A").point(lambda v: 255 if v > 16 else 0)
    gauche, haut, droite, bas = visible.getbbox()
    dessin = source.crop((gauche, haut, droite, bas))
    cote = int(max(dessin.size) * 1.08)
    toile = Image.new("RGBA", (cote, cote), (0, 0, 0, 0))
    toile.paste(dessin, ((cote - dessin.width) // 2, (cote - dessin.height) // 2), dessin)
    return toile


def inverser(marque: Image.Image) -> Image.Image:
    """Le vert foncé devient blanc cassé ; le jaune de l'accent reste tel quel."""
    inversee = marque.copy()
    pixels = inversee.load()
    for y in range(inversee.height):
        for x in range(inversee.width):
            r, g, b, a = pixels[x, y]
            if a and g > r and g >= b * 0.9 and r < 90:
                pixels[x, y] = (PAPIER[0], PAPIER[1], PAPIER[2], a)
    return inversee


def sur_pastille(marque: Image.Image, cote: int, marge: float = 0.17, rayon: float = 0.22) -> Image.Image:
    """Marque en couleur centrée sur une pastille claire arrondie (icônes d'application)."""
    sur = 4  # suréchantillonnage pour des coins nets
    grand = cote * sur
    pastille = Image.new("RGBA", (grand, grand), (0, 0, 0, 0))
    ImageDraw.Draw(pastille).rounded_rectangle((0, 0, grand - 1, grand - 1), int(grand * rayon), fill=PAPIER)
    interieur = int(grand * (1 - 2 * marge))
    dessin = marque.resize((interieur, interieur), Image.LANCZOS)
    pastille.paste(dessin, ((grand - interieur) // 2, (grand - interieur) // 2), dessin)
    return pastille.resize((cote, cote), Image.LANCZOS)


def enregistrer_png(image: Image.Image, chemin: Path, cote: int) -> None:
    chemin.parent.mkdir(parents=True, exist_ok=True)
    image.resize((cote, cote), Image.LANCZOS).save(chemin, optimize=True)
    print(f"{chemin.relative_to(RACINE)}  {cote}x{cote}  {chemin.stat().st_size // 1024} Ko")


def enregistrer_ico(marque: Image.Image, chemin: Path, tailles: list[int]) -> None:
    chemin.parent.mkdir(parents=True, exist_ok=True)
    # Chaque taille est dessinée à partir de la source (pas réduite depuis la plus grande) : traits plus nets en 16 px.
    images = [sur_pastille(marque, t) for t in tailles]
    images[-1].save(chemin, format="ICO", sizes=[(t, t) for t in tailles], append_images=images[:-1])
    print(f"{chemin.relative_to(RACINE)}  {tailles}  {chemin.stat().st_size // 1024} Ko")


def main() -> None:
    couleur = marque_carree()
    inversee = inverser(couleur)

    # Interface : 512 px couvre l'affichage 2x de la plus grande marque (filigrane de connexion).
    enregistrer_png(couleur, MARQUE / "marque-couleur.png", 512)
    enregistrer_png(inversee, MARQUE / "marque-inversee.png", 512)
    enregistrer_png(sur_pastille(couleur, 1024), MARQUE / "icone-application.png", 256)

    # Exécutable Windows : icône multi-tailles.
    enregistrer_ico(couleur, DESKTOP / "icone-application.ico", [16, 24, 32, 48, 64, 128, 256])

    # Navigateur : favicon, icône d'écran d'accueil, marque pour l'écran de démarrage.
    enregistrer_ico(couleur, NAVIGATEUR / "favicon.ico", [16, 32, 48])
    enregistrer_png(sur_pastille(couleur, 1024), NAVIGATEUR / "apple-touch-icon.png", 180)
    enregistrer_png(couleur, NAVIGATEUR / "marque-couleur.png", 256)
    enregistrer_png(inversee, NAVIGATEUR / "marque-inversee.png", 256)

    # Android : icône du lanceur, la marque reste dans la zone de sécurité.
    enregistrer_png(sur_pastille(couleur, 1024, marge=0.20, rayon=0.0), ANDROID / "Icon.png", 512)

    # Tableau de bord web (barre sombre : variante inversée ; page de connexion claire : couleur).
    enregistrer_png(inversee, WEB / "marque-inversee.png", 128)
    enregistrer_png(couleur, WEB / "marque-couleur.png", 256)
    enregistrer_ico(couleur, WEB.parent / "favicon.ico", [16, 32, 48])
    enregistrer_png(sur_pastille(couleur, 1024), WEB / "apple-touch-icon.png", 180)


if __name__ == "__main__":
    main()
