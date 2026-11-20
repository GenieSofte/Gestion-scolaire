using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using GenieSoft.Client.ViewModels.EmploiDuTemps;
using SkiaSharp;

namespace GenieSoft.Client.ViewModels.Statistiques;

/// <summary>
/// Rapport PDF des statistiques (A4 portrait), dessiné avec Skia comme les bulletins et l'emploi du temps : bandeau de l'école,
/// filtres appliqués, quatre chiffres clés en couleur, examens, âges, puis le tableau des classes (sur plusieurs pages si besoin).
/// Chaque valeur est écrite en chiffres à côté de sa couleur : lisible en noir et blanc et par un daltonien.
/// </summary>
public static class GenerateurPdfStatistiques
{
    private const float W = 595f, H = 842f, M = 36f;
    private const float Bas = H - 44f; // au-dessous : pied de page

    private static readonly SKColor SaugeFonce = SKColor.Parse("#1E4636");
    private static readonly SKColor Sauge = SKColor.Parse("#2D6A4F");
    private static readonly SKColor SaugeTeinte = SKColor.Parse("#EAF2ED");
    private static readonly SKColor Miel = SKColor.Parse("#D9A43B");
    private static readonly SKColor MielTeinte = SKColor.Parse("#FBF3E0");
    private static readonly SKColor MielEncre = SKColor.Parse("#5C4415");
    private static readonly SKColor Bleu = SKColor.Parse("#2B5F8A");
    private static readonly SKColor BleuTeinte = SKColor.Parse("#E8EFF5");
    private static readonly SKColor Rouge = SKColor.Parse("#9B2C2C");
    private static readonly SKColor RougeTeinte = SKColor.Parse("#F7E9E9");
    private static readonly SKColor Violet = SKColor.Parse("#6B4C9A");
    private static readonly SKColor VioletTeinte = SKColor.Parse("#F0EBF7");
    private static readonly SKColor Encre = SKColor.Parse("#12211B");
    private static readonly SKColor Muted = SKColor.Parse("#5A6B62");
    private static readonly SKColor Filet = SKColor.Parse("#E5E2D9");
    private static readonly SKColor Papier = SKColor.Parse("#FBFAF7");
    private static readonly SKColor Rail = SKColor.Parse("#EFEDE6");

    private static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Un morceau de page : sa hauteur, et comment le dessiner à partir de l'ordonnée donnée.</summary>
    private sealed record Bloc(float Hauteur, Action<SKCanvas, Polices, float> Dessiner, bool DansTableau = false);

    private static readonly Bloc EnteteTableau = new(24f, (c, p, y) => DessinerEnteteTableau(c, p, y));

    private const float HauteurEntete = 136f, HauteurEnteteSuite = 58f;

    public static void Ecrire(RapportStatistiques r, Stream sortie)
    {
        using var polices = new Polices();
        var pages = Paginer(Composer(r));
        using var pdf = SKDocument.CreatePdf(sortie, new SKDocumentPdfMetadata
        {
            Title = $"Statistiques {r.Annee} — {r.Ecole}", Author = r.EditePar, Creator = "GénieSchool", Producer = "GénieSchool",
            Creation = r.EditeLe, Modified = r.EditeLe,
        });
        for (var i = 0; i < pages.Count; i++)
        {
            var c = pdf.BeginPage(W, H);
            using (var fond = new SKPaint { Color = SKColors.White }) c.DrawRect(0, 0, W, H, fond);
            if (i == 0) DessinerEntete(c, polices, r); else DessinerEnteteSuite(c, polices, r);
            var y = M + (i == 0 ? HauteurEntete : HauteurEnteteSuite);
            foreach (var bloc in pages[i])
            {
                bloc.Dessiner(c, polices, y);
                y += bloc.Hauteur;
            }

            DessinerPied(c, polices, r, i + 1, pages.Count);
            pdf.EndPage();
        }

        pdf.Close();
    }

    /// <summary>Nombre de pages du rapport (tests).</summary>
    public static int CompterPages(RapportStatistiques r) => Paginer(Composer(r)).Count;

    private static List<List<Bloc>> Paginer(List<Bloc> blocs)
    {
        var pages = new List<List<Bloc>> { new() };
        var y = M + HauteurEntete;
        foreach (var bloc in blocs)
        {
            if (y + bloc.Hauteur > Bas && pages[^1].Count > 0)
            {
                pages.Add([]);
                y = M + HauteurEnteteSuite;
                // Le tableau des classes reprend sur la page suivante avec ses titres de colonnes.
                if (bloc.DansTableau)
                {
                    pages[^1].Add(EnteteTableau);
                    y += EnteteTableau.Hauteur;
                }
            }

            pages[^1].Add(bloc);
            y += bloc.Hauteur;
        }

        return pages;
    }

    // ---------------------------------------------------------------- contenu

    private static List<Bloc> Composer(RapportStatistiques r)
    {
        var blocs = new List<Bloc> { new(96f, (c, p, y) => DessinerChiffresCles(c, p, r, y)) };

        blocs.Add(Titre("Résultats aux examens", "Admis, ajournés et en attente pour l'année choisie"));
        foreach (var examen in r.Examens) blocs.Add(new(60f, (c, p, y) => DessinerExamen(c, p, examen, y)));

        blocs.Add(Titre("Effectif par âge", $"Répartition des {Nombre(r.Effectif)} élève(s) par tranche d'âge"));
        var maxAge = Math.Max(1, r.Ages.Select(a => a.Effectif).DefaultIfEmpty(0).Max());
        foreach (var age in r.Ages) blocs.Add(new(22f, (c, p, y) => DessinerBarreAge(c, p, age, r.Effectif, maxAge, y)));

        blocs.Add(Titre("Effectif par classe", "Filles, garçons et total, classe par classe"));
        if (r.Classes.Count == 0)
        {
            blocs.Add(new(40f, (c, p, y) => DessinerVide(c, p, "Aucun élève inscrit pour cette sélection.", y)));
            return blocs;
        }

        blocs.Add(EnteteTableau);
        var maxClasse = Math.Max(1, r.Classes.Max(x => x.Effectif));
        var rang = 0;
        foreach (var groupe in r.Classes.GroupBy(x => x.Cycle))
        {
            blocs.Add(new(22f, (c, p, y) => DessinerCycle(c, p, groupe.Key, y), true));
            foreach (var classe in groupe)
            {
                var pair = rang++ % 2 == 1;
                blocs.Add(new(20f, (c, p, y) => DessinerLigneClasse(c, p, classe, maxClasse, pair, y), true));
            }

            var lignes = groupe.ToList();
            blocs.Add(new(26f, (c, p, y) => DessinerTotal(c, p, $"Total {groupe.Key}", lignes.Sum(x => x.Filles), lignes.Sum(x => x.Garcons),
                lignes.Sum(x => x.Effectif), false, y), true));
        }

        blocs.Add(new(30f, (c, p, y) => DessinerTotal(c, p, "Total général", r.Classes.Sum(x => x.Filles), r.Classes.Sum(x => x.Garcons),
            r.Classes.Sum(x => x.Effectif), true, y + 4), true));
        return blocs;
    }

    private static Bloc Titre(string titre, string sousTitre) => new(48f, (c, p, y) =>
    {
        Texte(c, titre, M, y + 26, p.Bold, 13.5f, SaugeFonce);
        Texte(c, sousTitre, M, y + 40, p.Regular, 8.5f, Muted);
    });

    // ---------------------------------------------------------------- en-tête et pied

    private static void DessinerEntete(SKCanvas c, Polices p, RapportStatistiques r)
    {
        var bandeau = new SKRect(M, M, W - M, M + 84);
        Remplir(c, new SKRoundRect(bandeau, 12), SaugeFonce);
        // Liseré miel en bas du bandeau : la signature visuelle des documents GénieSchool.
        Remplir(c, new SKRect(bandeau.Left + 14, bandeau.Bottom - 4, bandeau.Right - 14, bandeau.Bottom - 1.5f), Miel);

        var xTexte = bandeau.Left + 20;
        if (r.Logo is { } octets && SKImage.FromEncodedData(octets) is { } logo)
        {
            using (logo)
            {
                var cadre = new SKRect(bandeau.Left + 16, bandeau.Top + 14, bandeau.Left + 16 + 54, bandeau.Top + 68);
                Remplir(c, new SKRoundRect(cadre, 9), Papier);
                DessinerImage(c, logo, SKRect.Inflate(cadre, -5, -5));
                xTexte = cadre.Right + 16;
            }
        }

        Texte(c, r.Ecole.ToUpperInvariant(), xTexte, bandeau.Top + 26, p.SemiBold, 9.5f, Miel, largeurMax: bandeau.Right - xTexte - 124);
        Texte(c, "Statistiques de l'établissement", xTexte, bandeau.Top + 52, p.Bold, 20f, Papier, largeurMax: bandeau.Right - xTexte - 124);
        Texte(c, "Tableau de bord de l'année scolaire", xTexte, bandeau.Top + 68, p.Regular, 8.5f, SaugeTeinte, largeurMax: bandeau.Right - xTexte - 124);

        var pastille = new SKRect(bandeau.Right - 112, bandeau.Top + 22, bandeau.Right - 16, bandeau.Top + 62);
        Remplir(c, new SKRoundRect(pastille, 8), Sauge);
        Texte(c, "ANNÉE SCOLAIRE", pastille.MidX, pastille.Top + 15, p.SemiBold, 6.5f, SaugeTeinte, SKTextAlign.Center);
        Texte(c, r.Annee, pastille.MidX, pastille.Top + 32, p.Bold, 12f, Papier, SKTextAlign.Center, pastille.Width - 8);

        // Filtres appliqués : un chiffre n'est jamais lu sans son contexte.
        var y = bandeau.Bottom + 14;
        Texte(c, "FILTRES APPLIQUÉS", M, y + 12.5f, p.SemiBold, 7f, Muted);
        var x = M + 92f;
        foreach (var (libelle, valeur) in new[] { ("Cycle", r.Cycle), ("Classe", r.Classe), ("Sexe", r.Sexe) })
        {
            var texte = $"{libelle} : {valeur}";
            using var font = Font(p.Medium, 8.5f);
            var largeur = Math.Min(font.MeasureText(texte) + 20, W - M - x);
            if (largeur < 40) break;
            var puce = new SKRect(x, y, x + largeur, y + 18);
            Remplir(c, new SKRoundRect(puce, 9), SaugeTeinte);
            Texte(c, texte, puce.MidX, y + 12.5f, p.Medium, 8.5f, SaugeFonce, SKTextAlign.Center, largeur - 12);
            x += largeur + 8;
        }
    }

    private static void DessinerEnteteSuite(SKCanvas c, Polices p, RapportStatistiques r)
    {
        Texte(c, r.Ecole.ToUpperInvariant(), M, M + 12, p.SemiBold, 8f, Sauge, largeurMax: W - 2 * M - 230);
        Texte(c, "Statistiques de l'établissement", M, M + 30, p.Bold, 13f, SaugeFonce);
        Texte(c, $"{r.Annee} · {r.Cycle} · {r.Classe} · {r.Sexe}", W - M, M + 30, p.Regular, 8.5f, Muted, SKTextAlign.Right, 220);
        Remplir(c, new SKRect(M, M + 40, W - M, M + 41.5f), Miel);
    }

    private static void DessinerPied(SKCanvas c, Polices p, RapportStatistiques r, int page, int pages)
    {
        Remplir(c, new SKRect(M, H - 34, W - M, H - 33.2f), Filet);
        Texte(c, $"Édité le {r.EditeLe.ToString("dd/MM/yyyy 'à' HH:mm", Fr)} par {r.EditePar} · GénieSchool", M, H - 20, p.Regular, 7.5f, Muted,
            largeurMax: W - 2 * M - 80);
        Texte(c, $"Page {page} / {pages}", W - M, H - 20, p.SemiBold, 7.5f, Sauge, SKTextAlign.Right);
    }

    // ---------------------------------------------------------------- chiffres clés

    private static void DessinerChiffresCles(SKCanvas c, Polices p, RapportStatistiques r, float y)
    {
        const float espace = 10f, hauteur = 84f;
        var largeur = (W - 2 * M - 3 * espace) / 4;
        var avecSexe = (r.Filles ?? 0) + (r.Garcons ?? 0);
        var cartes = new (string Titre, string Valeur, string Detail, SKColor Couleur, SKColor Teinte)[]
        {
            ("Effectif total", Nombre(r.Effectif), "élève(s) inscrit(s)", Sauge, SaugeTeinte),
            ("Classes", Nombre(r.NombreClasses), "classe(s) avec élèves", Bleu, BleuTeinte),
            ("Filles", avecSexe == 0 ? "—" : Pourcent((double)r.Filles!.Value / avecSexe),
                avecSexe == 0 ? "sexe non renseigné" : $"{Nombre(r.Filles!.Value)} fille(s) · {Nombre(r.Garcons!.Value)} garçon(s)", Violet, VioletTeinte),
            ("Taux de réussite", r.TauxReussite is { } t ? Pourcent(t) : "—",
                r.AvecResultat == 0 ? "aucun résultat" : $"{Nombre(r.Admis)} admis sur {Nombre(r.AvecResultat)}", Miel, MielTeinte),
        };

        for (var i = 0; i < cartes.Length; i++)
        {
            var (titre, valeur, detail, couleur, teinte) = cartes[i];
            var x = M + i * (largeur + espace);
            Remplir(c, new SKRoundRect(new SKRect(x, y, x + largeur, y + hauteur), 10), teinte);
            using (var point = new SKPaint { Color = couleur, IsAntialias = true }) c.DrawCircle(x + 16, y + 17, 4, point);
            Texte(c, titre.ToUpperInvariant(), x + 26, y + 20, p.SemiBold, 7f, couleur, largeurMax: largeur - 32);
            Texte(c, valeur, x + 14, y + 52, p.Bold, 24f, Encre, largeurMax: largeur - 22);
            Texte(c, detail, x + 14, y + 72, p.Regular, 7.5f, Muted, largeurMax: largeur - 22);

            // Sous les filles : la proportion filles / garçons en barre (violet / bleu), les nombres restent écrits au-dessus.
            if (i == 2 && avecSexe > 0)
            {
                var rail = new SKRect(x + 14, y + 59, x + largeur - 14, y + 63);
                Remplir(c, new SKRoundRect(rail, 2), Bleu);
                Remplir(c, new SKRoundRect(new SKRect(rail.Left, rail.Top, rail.Left + rail.Width * r.Filles!.Value / avecSexe, rail.Bottom), 2), Violet);
            }
        }
    }

    // ---------------------------------------------------------------- examens

    private static void DessinerExamen(SKCanvas c, Polices p, ResultatExamenRapport e, float y)
    {
        var carte = new SKRoundRect(new SKRect(M, y, W - M, y + 52), 10);
        Remplir(c, carte, Papier);
        Contour(c, carte, Filet);
        Texte(c, e.Nom, M + 14, y + 21, p.Bold, 11f, SaugeFonce);

        if (!e.Disponible || e.Inscrits == 0)
        {
            Texte(c, "Aucun résultat enregistré pour cette sélection.", M + 14, y + 38, p.Regular, 8.5f, Muted);
            return;
        }

        Texte(c, $"{Nombre(e.Inscrits)} candidat(s)", M + 14, y + 38, p.Regular, 8.5f, Muted);
        if (e.Taux is { } taux)
        {
            var reussi = taux >= 0.5;
            var badge = new SKRect(W - M - 104, y + 9, W - M - 12, y + 27);
            Remplir(c, new SKRoundRect(badge, 9), reussi ? SaugeTeinte : RougeTeinte);
            Texte(c, $"Réussite {Pourcent(taux)}", badge.MidX, y + 21.5f, p.SemiBold, 8f, reussi ? SaugeFonce : Rouge, SKTextAlign.Center);
        }

        // Légende chiffrée, puis barre empilée admis (vert) / ajournés (rouge) / en attente (miel).
        var xl = M + 130f;
        foreach (var (libelle, n, couleur) in new[] { ("Admis", e.Admis, Sauge), ("Ajournés", e.Ajournes, Rouge), ("En attente", e.EnAttente, Miel) })
        {
            using (var point = new SKPaint { Color = couleur, IsAntialias = true }) c.DrawCircle(xl + 3, y + 18, 3, point);
            var texte = $"{libelle} {Nombre(n)}";
            Texte(c, texte, xl + 10, y + 21, p.Medium, 8f, Encre);
            using var font = Font(p.Medium, 8f);
            xl += font.MeasureText(texte) + 26;
        }

        var rail = new SKRect(M + 130, y + 32, W - M - 14, y + 40);
        Remplir(c, new SKRoundRect(rail, 4), Rail);
        var x = rail.Left;
        foreach (var (n, couleur) in new[] { (e.Admis, Sauge), (e.Ajournes, Rouge), (e.EnAttente, Miel) })
        {
            if (n == 0) continue;
            var l = rail.Width * n / e.Inscrits;
            Remplir(c, new SKRoundRect(new SKRect(x, rail.Top, x + l, rail.Bottom), 4), couleur);
            x += l;
        }
    }

    // ---------------------------------------------------------------- âges

    private static void DessinerBarreAge(SKCanvas c, Polices p, LigneAgeRapport a, int total, int max, float y)
    {
        Texte(c, a.Tranche, M, y + 14, p.Medium, 9f, Encre);
        var rail = new SKRect(M + 90, y + 7, W - M - 110, y + 15);
        Remplir(c, new SKRoundRect(rail, 4), Rail);
        if (a.Effectif > 0)
            Remplir(c, new SKRoundRect(new SKRect(rail.Left, rail.Top, rail.Left + rail.Width * a.Effectif / max, rail.Bottom), 4), Bleu);
        Texte(c, Nombre(a.Effectif), W - M - 60, y + 14, p.Bold, 9f, Encre, SKTextAlign.Right);
        Texte(c, total == 0 ? "—" : Pourcent((double)a.Effectif / total), W - M, y + 14, p.Regular, 8.5f, Muted, SKTextAlign.Right);
    }

    // ---------------------------------------------------------------- classes

    // classe | filles | garçons | effectif | barre jusqu'au bord
    private static readonly float[] Colonnes = [M + 12, 300, 360, 420, W - M - 12];

    private static void DessinerEnteteTableau(SKCanvas c, Polices p, float y)
    {
        Remplir(c, new SKRoundRect(new SKRect(M, y, W - M, y + 20), 6), SaugeFonce);
        Texte(c, "CLASSE", Colonnes[0], y + 13.5f, p.SemiBold, 7.5f, Papier);
        Texte(c, "FILLES", Colonnes[1], y + 13.5f, p.SemiBold, 7.5f, Papier, SKTextAlign.Right);
        Texte(c, "GARÇONS", Colonnes[2], y + 13.5f, p.SemiBold, 7.5f, Papier, SKTextAlign.Right);
        Texte(c, "EFFECTIF", Colonnes[3], y + 13.5f, p.SemiBold, 7.5f, Papier, SKTextAlign.Right);
    }

    private static void DessinerCycle(SKCanvas c, Polices p, string cycle, float y)
    {
        Remplir(c, new SKRoundRect(new SKRect(M, y + 2, W - M, y + 20), 4), SaugeTeinte);
        Texte(c, cycle.ToUpperInvariant(), Colonnes[0], y + 15, p.Bold, 8f, SaugeFonce);
    }

    private static void DessinerLigneClasse(SKCanvas c, Polices p, LigneClasseRapport l, int max, bool pair, float y)
    {
        if (pair) Remplir(c, new SKRect(M, y, W - M, y + 20), Papier);
        Texte(c, l.Classe, Colonnes[0] + 8, y + 14, p.Medium, 9f, Encre, largeurMax: Colonnes[1] - Colonnes[0] - 60);
        Texte(c, Nombre(l.Filles), Colonnes[1], y + 14, p.Regular, 9f, Violet, SKTextAlign.Right);
        Texte(c, Nombre(l.Garcons), Colonnes[2], y + 14, p.Regular, 9f, Bleu, SKTextAlign.Right);
        Texte(c, Nombre(l.Effectif), Colonnes[3], y + 14, p.Bold, 9f, Encre, SKTextAlign.Right);
        var rail = new SKRect(Colonnes[3] + 16, y + 7, Colonnes[4], y + 13);
        Remplir(c, new SKRoundRect(rail, 3), Rail);
        if (l.Effectif > 0)
            Remplir(c, new SKRoundRect(new SKRect(rail.Left, rail.Top, rail.Left + rail.Width * l.Effectif / max, rail.Bottom), 3), Sauge);
    }

    private static void DessinerTotal(SKCanvas c, Polices p, string libelle, int filles, int garcons, int effectif, bool general, float y)
    {
        if (general) Remplir(c, new SKRoundRect(new SKRect(M, y, W - M, y + 22), 6), MielTeinte);
        else Remplir(c, new SKRect(M, y + 1, W - M, y + 1.8f), Filet);
        var couleur = general ? MielEncre : SaugeFonce;
        Texte(c, libelle, Colonnes[0], y + 15, p.Bold, 9f, couleur);
        Texte(c, Nombre(filles), Colonnes[1], y + 15, p.Bold, 9f, couleur, SKTextAlign.Right);
        Texte(c, Nombre(garcons), Colonnes[2], y + 15, p.Bold, 9f, couleur, SKTextAlign.Right);
        Texte(c, Nombre(effectif), Colonnes[3], y + 15, p.Bold, 9.5f, couleur, SKTextAlign.Right);
    }

    private static void DessinerVide(SKCanvas c, Polices p, string message, float y)
    {
        var cadre = new SKRect(M, y, W - M, y + 32);
        Remplir(c, new SKRoundRect(cadre, 8), Papier);
        Texte(c, message, cadre.MidX, y + 20, p.Regular, 9f, Muted, SKTextAlign.Center);
    }

    // ---------------------------------------------------------------- outils

    /// <summary>Espace ordinaire entre les milliers : l'espace fine insécable du français n'est pas dans toutes les polices.</summary>
    public static string Nombre(int n) => n.ToString("#,0", Fr).Replace(' ', ' ').Replace(' ', ' ');

    public static string Pourcent(double part)
    {
        var valeur = Math.Round(part * 100, 1);
        return valeur.ToString(valeur % 1 == 0 ? "0" : "0.0", Fr) + " %";
    }

    internal static void Texte(SKCanvas c, string texte, float x, float y, SKTypeface police, float taille, SKColor couleur,
        SKTextAlign alignement = SKTextAlign.Left, float largeurMax = 1000f)
    {
        using var font = Font(police, taille);
        using var paint = new SKPaint { Color = couleur, IsAntialias = true };
        c.DrawText(GenerateurPdfEmploiDuTemps.Ellipse(texte, font, largeurMax), x, y, alignement, font, paint);
    }

    internal static SKFont Font(SKTypeface police, float taille) =>
        new(police, taille) { Subpixel = true, LinearMetrics = true, Hinting = SKFontHinting.None, Edging = SKFontEdging.Antialias };

    internal static void Remplir(SKCanvas c, SKRoundRect r, SKColor couleur)
    {
        using var paint = new SKPaint { Color = couleur, IsAntialias = true };
        c.DrawRoundRect(r, paint);
    }

    internal static void Remplir(SKCanvas c, SKRect r, SKColor couleur)
    {
        using var paint = new SKPaint { Color = couleur, IsAntialias = true };
        c.DrawRect(r, paint);
    }

    private static void Contour(SKCanvas c, SKRoundRect r, SKColor couleur)
    {
        using var paint = new SKPaint { Color = couleur, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 0.8f };
        c.DrawRoundRect(r, paint);
    }

    internal static void DessinerImage(SKCanvas c, SKImage image, SKRect cadre)
    {
        var echelle = Math.Min(cadre.Width / image.Width, cadre.Height / image.Height);
        var (l, h) = (image.Width * echelle, image.Height * echelle);
        var cible = new SKRect(cadre.MidX - l / 2, cadre.MidY - h / 2, cadre.MidX + l / 2, cadre.MidY + h / 2);
        c.DrawImage(image, cible, new SKSamplingOptions(SKCubicResampler.Mitchell));
    }

    internal sealed class Polices : IDisposable
    {
        public SKTypeface Regular { get; } = Charger("PublicSans-Regular.otf", SKFontStyle.Normal);
        public SKTypeface Medium { get; } = Charger("PublicSans-Medium.otf", SKFontStyle.Normal);
        public SKTypeface SemiBold { get; } = Charger("PublicSans-SemiBold.otf", SKFontStyle.Bold);
        public SKTypeface Bold { get; } = Charger("PublicSans-Bold.otf", SKFontStyle.Bold);

        private static SKTypeface Charger(string fichier, SKFontStyle repli)
        {
            try
            {
                using var flux = typeof(GenerateurPdfStatistiques).Assembly.GetManifestResourceStream($"GenieSoft.Client.Polices.{fichier}");
                if (flux is not null && SKTypeface.FromStream(flux) is { } police) return police;
            }
            catch (Exception)
            {
                // Ressources indisponibles (hors application) : police du système.
            }

            return SKTypeface.FromFamilyName("Public Sans", repli) ?? SKTypeface.Default;
        }

        public void Dispose()
        {
            Regular.Dispose(); Medium.Dispose(); SemiBold.Dispose(); Bold.Dispose();
        }
    }
}
