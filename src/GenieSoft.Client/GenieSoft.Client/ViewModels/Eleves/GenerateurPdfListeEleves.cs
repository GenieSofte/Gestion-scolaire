using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GenieSoft.Client.ViewModels.Statistiques;
using SkiaSharp;
using P = GenieSoft.Client.ViewModels.Statistiques.GenerateurPdfStatistiques;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>
/// PDF de la liste des élèves (RAPPORT.md §160) : A4 paysage aux couleurs des documents GénieSchool (mêmes polices et même bandeau que
/// les statistiques). Une ligne sur deux teintée, titres de colonnes répétés sur chaque page, statut en couleur, synthèse
/// (effectif, filles, garçons) en fin de liste, « Page n / N ». Pour une seule classe, la colonne Classe laisse sa place aux noms.
/// </summary>
public static class GenerateurPdfListeEleves
{
    private const float W = 842f, H = 595f, M = 32f;
    private const float Bas = H - 40f;
    private const float HauteurEntete = 104f, HauteurEnteteSuite = 50f, HauteurTitres = 24f, HauteurLigne = 19f, HauteurSynthese = 46f;

    private static readonly SKColor SaugeFonce = SKColor.Parse("#1E4636"), Sauge = SKColor.Parse("#2D6A4F"), SaugeTeinte = SKColor.Parse("#EAF2ED"),
        Zebre = SKColor.Parse("#F5F8F6"), Miel = SKColor.Parse("#D9A43B"), MielTeinte = SKColor.Parse("#FBF3E0"), MielEncre = SKColor.Parse("#5C4415"),
        Encre = SKColor.Parse("#12211B"), Muted = SKColor.Parse("#5A6B62"), Filet = SKColor.Parse("#E5E2D9"), Papier = SKColor.Parse("#FBFAF7"),
        Gris = SKColor.Parse("#EFEDE6"), GrisEncre = SKColor.Parse("#6B7570");

    private sealed record Colonne(string Titre, float Largeur, SKTextAlign Alignement, Func<EleveExporte, int, string> Valeur, bool Gras = false);

    private static List<Colonne> Colonnes(bool avecClasse)
    {
        var colonnes = new List<Colonne>
        {
            new("N°", 34, SKTextAlign.Center, (_, i) => (i + 1).ToString()),
            new("Matricule", 86, SKTextAlign.Left, (e, _) => e.Matricule),
            new("Nom", 0, SKTextAlign.Left, (e, _) => e.Nom, Gras: true),
            new("Prénom", 0, SKTextAlign.Left, (e, _) => e.Prenom),
        };
        if (avecClasse) colonnes.Add(new("Classe", 78, SKTextAlign.Left, (e, _) => e.Classe));
        colonnes.AddRange([
            new("Sexe", 50, SKTextAlign.Center, (e, _) => e.Sexe),
            new("Né(e) le", 74, SKTextAlign.Center, (e, _) => e.DateNaissance?.ToString("dd/MM/yyyy") ?? "—"),
            new("Âge", 38, SKTextAlign.Center, (e, _) => e.Age?.ToString() ?? "—"),
            new("Lieu de naissance", 0, SKTextAlign.Left, (e, _) => e.LieuNaissance),
            new("Statut", 70, SKTextAlign.Center, (e, _) => e.Statut),
        ]);
        // Les colonnes à 0 se partagent le reste (Nom, Prénom, Lieu) : 40 %, 35 %, 25 %.
        var reste = W - 2 * M - colonnes.Sum(c => c.Largeur);
        var parts = new Dictionary<string, float> { ["Nom"] = 0.40f, ["Prénom"] = 0.35f, ["Lieu de naissance"] = 0.25f };
        return colonnes.Select(c => c.Largeur > 0 ? c : c with { Largeur = reste * parts[c.Titre] }).ToList();
    }

    public static void Ecrire(ExportListeEleves export, Stream sortie)
    {
        using var polices = new P.Polices();
        var colonnes = Colonnes(export.ClasseUnique is null);
        var pages = Paginer(export.Eleves.Count);
        using var pdf = SKDocument.CreatePdf(sortie, new SKDocumentPdfMetadata
        {
            Title = $"{export.Titre} — {export.Ecole}", Author = export.EditePar, Creator = "GénieSchool", Producer = "GénieSchool",
            Creation = export.EditeLe, Modified = export.EditeLe,
        });

        for (var p = 0; p < pages.Count; p++)
        {
            var c = pdf.BeginPage(W, H);
            using (var fond = new SKPaint { Color = SKColors.White }) c.DrawRect(0, 0, W, H, fond);
            if (p == 0) DessinerEntete(c, polices, export); else DessinerEnteteSuite(c, polices, export);
            var y = M + (p == 0 ? HauteurEntete : HauteurEnteteSuite);

            DessinerTitres(c, polices, colonnes, y);
            y += HauteurTitres;
            var (debut, nombre) = pages[p];
            for (var i = debut; i < debut + nombre; i++)
            {
                DessinerLigne(c, polices, colonnes, export.Eleves[i], i, y);
                y += HauteurLigne;
            }

            if (export.Eleves.Count == 0)
            {
                P.Texte(c, "Aucun élève ne correspond aux filtres de l'écran.", W / 2, y + 24, polices.Medium, 10f, Muted, SKTextAlign.Center);
            }

            if (p == pages.Count - 1) DessinerSynthese(c, polices, export, y + 10);
            DessinerPied(c, polices, export, p + 1, pages.Count);
            pdf.EndPage();
        }

        pdf.Close();
    }

    /// <summary>Nombre de pages (tests).</summary>
    public static int CompterPages(int nombreEleves) => Paginer(nombreEleves).Count;

    /// <summary>Découpe en pages : (première ligne, nombre de lignes). La dernière page garde la place de la synthèse.</summary>
    public static List<(int Debut, int Nombre)> Paginer(int total)
    {
        var pages = new List<(int, int)>();
        var debut = 0;
        var premiere = true;
        while (true)
        {
            var haut = M + (premiere ? HauteurEntete : HauteurEnteteSuite) + HauteurTitres;
            var place = (int)((Bas - haut) / HauteurLigne);
            var reste = total - debut;
            if (reste <= place && haut + reste * HauteurLigne + HauteurSynthese + 10 <= Bas)
            {
                pages.Add((debut, reste));
                return pages;
            }

            var nombre = Math.Min(place, Math.Max(reste, 1));
            if (reste <= place) nombre = Math.Max(reste - 1, 0); // une ligne passe sur la page de la synthèse
            pages.Add((debut, nombre));
            debut += nombre;
            premiere = false;
        }
    }

    private static void DessinerEntete(SKCanvas c, P.Polices p, ExportListeEleves e)
    {
        var bandeau = new SKRect(M, M, W - M, M + 74);
        P.Remplir(c, new SKRoundRect(bandeau, 12), SaugeFonce);
        P.Remplir(c, new SKRect(bandeau.Left + 14, bandeau.Bottom - 4, bandeau.Right - 14, bandeau.Bottom - 1.5f), Miel);

        var x = bandeau.Left + 20;
        if (e.Logo is { } octets && SKImage.FromEncodedData(octets) is { } logo)
        {
            using (logo)
            {
                var cadre = new SKRect(bandeau.Left + 14, bandeau.Top + 11, bandeau.Left + 14 + 50, bandeau.Top + 61);
                P.Remplir(c, new SKRoundRect(cadre, 9), Papier);
                P.DessinerImage(c, logo, SKRect.Inflate(cadre, -5, -5));
                x = cadre.Right + 16;
            }
        }

        var largeur = bandeau.Right - x - 250;
        P.Texte(c, e.Ecole.ToUpperInvariant(), x, bandeau.Top + 22, p.SemiBold, 9f, Miel, largeurMax: largeur);
        P.Texte(c, e.Titre, x, bandeau.Top + 46, p.Bold, 19f, Papier, largeurMax: largeur);
        P.Texte(c, e.Filtres, x, bandeau.Top + 62, p.Regular, 8.5f, SaugeTeinte, largeurMax: largeur);

        // Trois pastilles : année, effectif, filles / garçons.
        var pastilles = new[] { ("ANNÉE SCOLAIRE", e.Annee), ("ÉLÈVES", P.Nombre(e.Eleves.Count)), ("FILLES · GARÇONS", $"{e.Filles} · {e.Garcons}") };
        var droite = bandeau.Right - 14;
        foreach (var (libelle, valeur) in pastilles.Reverse())
        {
            var cadre = new SKRect(droite - 76, bandeau.Top + 17, droite, bandeau.Top + 55);
            P.Remplir(c, new SKRoundRect(cadre, 8), Sauge);
            P.Texte(c, libelle, cadre.MidX, cadre.Top + 14, p.SemiBold, 6f, SaugeTeinte, SKTextAlign.Center, cadre.Width - 6);
            P.Texte(c, valeur, cadre.MidX, cadre.Top + 30, p.Bold, 11.5f, Papier, SKTextAlign.Center, cadre.Width - 6);
            droite = cadre.Left - 6;
        }
    }

    private static void DessinerEnteteSuite(SKCanvas c, P.Polices p, ExportListeEleves e)
    {
        P.Texte(c, e.Ecole.ToUpperInvariant(), M, M + 12, p.SemiBold, 8f, Sauge, largeurMax: W - 2 * M - 260);
        P.Texte(c, e.Titre, M, M + 30, p.Bold, 13f, SaugeFonce, largeurMax: W - 2 * M - 260);
        P.Texte(c, $"Année {e.Annee} · {e.Eleves.Count} élève(s)", W - M, M + 30, p.Regular, 8.5f, Muted, SKTextAlign.Right, 250);
        P.Remplir(c, new SKRect(M, M + 38, W - M, M + 39.5f), Miel);
    }

    private static void DessinerTitres(SKCanvas c, P.Polices p, List<Colonne> colonnes, float y)
    {
        P.Remplir(c, new SKRoundRect(new SKRect(M, y, W - M, y + HauteurTitres - 3), 6), SaugeFonce);
        var x = M;
        foreach (var col in colonnes)
        {
            P.Texte(c, col.Titre.ToUpperInvariant(), Ancre(col, x), y + 14, p.SemiBold, 7f, Papier, col.Alignement, col.Largeur - 10);
            x += col.Largeur;
        }
    }

    private static void DessinerLigne(SKCanvas c, P.Polices p, List<Colonne> colonnes, EleveExporte e, int index, float y)
    {
        if (index % 2 == 1) P.Remplir(c, new SKRect(M, y, W - M, y + HauteurLigne), Zebre);
        P.Remplir(c, new SKRect(M, y + HauteurLigne - 0.6f, W - M, y + HauteurLigne), Filet);
        var x = M;
        foreach (var col in colonnes)
        {
            var texte = col.Valeur(e, index);
            if (col.Titre == "Statut")
            {
                var actif = texte == "Actif";
                var puce = new SKRect(x + col.Largeur / 2 - 26, y + 3.5f, x + col.Largeur / 2 + 26, y + HauteurLigne - 3.5f);
                P.Remplir(c, new SKRoundRect(puce, 6), actif ? SaugeTeinte : Gris);
                P.Texte(c, texte, puce.MidX, y + 12.8f, p.SemiBold, 7.5f, actif ? Sauge : GrisEncre, SKTextAlign.Center, puce.Width - 4);
            }
            else
            {
                var couleur = col.Titre == "N°" ? Muted : (texte == ExportListeEleves.NonInscrit ? GrisEncre : Encre);
                P.Texte(c, texte, Ancre(col, x), y + 13, col.Gras ? p.SemiBold : p.Regular, 8.5f, couleur, col.Alignement, col.Largeur - 10);
            }

            x += col.Largeur;
        }
    }

    private static void DessinerSynthese(SKCanvas c, P.Polices p, ExportListeEleves e, float y)
    {
        var cadre = new SKRect(M, y, W - M, y + 34);
        P.Remplir(c, new SKRoundRect(cadre, 8), MielTeinte);
        var autres = e.Eleves.Count - e.Filles - e.Garcons;
        var texte = $"Effectif : {e.Eleves.Count}   ·   Filles : {e.Filles}   ·   Garçons : {e.Garcons}" + (autres > 0 ? $"   ·   Sexe non renseigné : {autres}" : string.Empty);
        P.Texte(c, texte, cadre.Left + 16, cadre.MidY + 4, p.SemiBold, 9.5f, MielEncre, largeurMax: cadre.Width - 32);
    }

    private static void DessinerPied(SKCanvas c, P.Polices p, ExportListeEleves e, int page, int pages)
    {
        P.Remplir(c, new SKRect(M, H - 30, W - M, H - 29.2f), Filet);
        P.Texte(c, $"Édité le {e.EditeLeTexte} par {e.EditePar} · GénieSchool · Document confidentiel : données personnelles d'élèves",
            M, H - 17, p.Regular, 7.5f, Muted, largeurMax: W - 2 * M - 80);
        P.Texte(c, $"Page {page} / {pages}", W - M, H - 17, p.SemiBold, 7.5f, Sauge, SKTextAlign.Right);
    }

    private static float Ancre(Colonne col, float x) => col.Alignement switch
    {
        SKTextAlign.Center => x + col.Largeur / 2,
        SKTextAlign.Right => x + col.Largeur - 6,
        _ => x + 6,
    };
}
