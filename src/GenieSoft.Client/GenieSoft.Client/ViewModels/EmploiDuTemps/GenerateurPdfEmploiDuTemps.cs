using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SkiaSharp;

namespace GenieSoft.Client.ViewModels.EmploiDuTemps;

/// <summary>Feuille de l'emploi du temps mural, en paysage.</summary>
public enum FormatFeuilleEdt { A4, A3 }

/// <summary>
/// PDF mural de l'emploi du temps, dessiné directement avec Skia (SKDocument, comme les bulletins) : une page par sujet, A4 ou
/// A3 paysage, thème clair, Public Sans embarquée. Tout est mis à l'échelle de la feuille : l'A3 est l'A4 agrandi (× 1,414).
/// </summary>
public static class GenerateurPdfEmploiDuTemps
{
    private static readonly SKColor SaugeFonce = SKColor.Parse("#1E4636");
    private static readonly SKColor Sauge = SKColor.Parse("#2D6A4F");
    private static readonly SKColor SaugeTeinte = SKColor.Parse("#EAF2ED");
    private static readonly SKColor Miel = SKColor.Parse("#E9C46A");
    private static readonly SKColor EncreTexte = SKColor.Parse("#12211B");
    private static readonly SKColor Muted = SKColor.Parse("#5A6B62");
    private static readonly SKColor Filet = SKColor.Parse("#E5E2D9");
    private static readonly SKColor Papier = SKColor.Parse("#FBFAF7");

    public static void Ecrire(IReadOnlyList<DocumentEmploiDuTemps> documents, Stream sortie, FormatFeuilleEdt format) =>
        Ecrire(documents, sortie, format, null);

    /// <summary><paramref name="journal"/> (tests) : les lignes réellement écrites dans chaque bloc.</summary>
    public static void Ecrire(IReadOnlyList<DocumentEmploiDuTemps> documents, Stream sortie, FormatFeuilleEdt format, List<(BlocEdt Bloc, string[] Lignes)>? journal)
    {
        _journal = journal;
        if (documents.Count == 0) throw new ArgumentException("Il faut au moins un emploi du temps.", nameof(documents));
        var (largeur, hauteur) = format == FormatFeuilleEdt.A3 ? (1191f, 842f) : (842f, 595f);
        var maintenant = DateTime.Now;
        using var polices = new Polices();
        using var pdf = SKDocument.CreatePdf(sortie, new SKDocumentPdfMetadata
        {
            Title = documents.Count == 1 ? documents[0].Titre : "Emplois du temps",
            Creator = "GénieSchool", Producer = "GénieSchool", Creation = maintenant, Modified = maintenant,
        });
        for (var i = 0; i < documents.Count; i++)
        {
            var toile = pdf.BeginPage(largeur, hauteur);
            toile.Scale(largeur / 842f); // On dessine toujours sur une feuille A4 (842 × 595 pt), agrandie pour l'A3.
            DessinerPage(toile, documents[i], polices, i + 1, documents.Count);
            pdf.EndPage();
        }

        pdf.Close();
        _journal = null;
    }

    [ThreadStatic] private static List<(BlocEdt, string[])>? _journal;

    private static void DessinerPage(SKCanvas c, DocumentEmploiDuTemps doc, Polices p, int page, int pages)
    {
        const float W = 842f, H = 595f, M = 26f;
        using var fond = new SKPaint { Color = SKColors.White };
        c.DrawRect(0, 0, W, H, fond);

        // Bandeau : logo, école, titre, année/période.
        const float hb = 62f;
        var bandeau = new SKRect(M, M - 6, W - M, M - 6 + hb);
        Remplir(c, new SKRoundRect(bandeau, 10), SaugeFonce);
        var xTexte = bandeau.Left + 18;
        if (doc.Ecole.Logo is { } logoOctets && SKImage.FromEncodedData(logoOctets) is { } logo)
        {
            using (logo)
            {
                var cadre = new SKRect(bandeau.Left + 12, bandeau.Top + 9, bandeau.Left + 12 + 44, bandeau.Top + 53);
                Remplir(c, new SKRoundRect(cadre, 7), Papier);
                DessinerImage(c, logo, SKRect.Inflate(cadre, -4, -4));
                xTexte = cadre.Right + 14;
            }
        }

        Texte(c, doc.Ecole.Nom.ToUpperInvariant(), xTexte, bandeau.Top + 21, p.SemiBold, 9.5f, Miel, SKTextAlign.Left, bandeau.Width * 0.55f, espacement: 0.8f);
        Texte(c, doc.Titre, xTexte, bandeau.Top + 47, p.Bold, 22f, Papier, SKTextAlign.Left, bandeau.Right - xTexte - 200);
        // Emploi du temps de la semaine : la semaine passe en gros, l'année en dessous.
        var (haut, bas) = doc.Periode?.StartsWith("Semaine", StringComparison.Ordinal) == true ? (doc.Periode, doc.AnneeScolaire) : (doc.AnneeScolaire, doc.Periode);
        if (haut is not null) Texte(c, haut, bandeau.Right - 18, bandeau.Top + 27, p.SemiBold, 11f, Papier, SKTextAlign.Right, 260);
        if (bas is not null) Texte(c, bas, bandeau.Right - 18, bandeau.Top + 44, p.Regular, 8.5f, Papier.WithAlpha(200), SKTextAlign.Right, 260);
        using (var miel = new SKPaint { Color = Miel, IsAntialias = true })
            c.DrawRoundRect(new SKRect(bandeau.Left + 10, bandeau.Bottom + 4, bandeau.Right - 10, bandeau.Bottom + 6), 1, 1, miel);

        // Pied et légende, depuis le bas.
        var yPied = H - M + 8;
        using (var trait = new SKPaint { Color = Filet, StrokeWidth = 0.6f, IsAntialias = true })
            c.DrawLine(M, yPied - 13, W - M, yPied - 13, trait);
        Texte(c, doc.EditeLeAffiche, M, yPied, p.Regular, 8f, Muted, SKTextAlign.Left, 250);
        Texte(c, "GénieSchool", W / 2, yPied, p.SemiBold, 8f, Sauge, SKTextAlign.Center, 200);
        Texte(c, $"Page {page} / {pages}", W - M, yPied, p.Regular, 8f, Muted, SKTextAlign.Right, 150);

        var visuels = new[] { doc.Ecole.Signature, doc.Ecole.Cachet }.Where(v => v is not null).ToList();
        var largeurVisuels = visuels.Count * 70f;
        // Hauteur mesurée au pire (toutes les abréviations nommées) ; la légende ne nomme ensuite que celles vraiment utilisées.
        var tous = doc.Legende.Select(l => l.Matiere).ToHashSet();
        var hLegende = MesurerLegende(doc, p, W - 2 * M - largeurVisuels, tous);
        var yLegende = yPied - 20 - hLegende;
        var xv = W - M - largeurVisuels;
        foreach (var v in visuels)
        {
            using var img = SKImage.FromEncodedData(v!);
            if (img is not null) DessinerImage(c, img, new SKRect(xv + 6, yLegende - 6, xv + 66, yLegende + Math.Max(hLegende, 44)));
            xv += 70;
        }

        // Grille.
        var grille = new SKRect(M, bandeau.Bottom + 16, W - M, yLegende - 12);
        var abregees = DessinerGrille(c, doc, p, grille);
        DessinerLegende(c, doc, p, M, yLegende, W - 2 * M - largeurVisuels, abregees);
    }

    private static HashSet<string> DessinerGrille(SKCanvas c, DocumentEmploiDuTemps doc, Polices p, SKRect r)
    {
        const float colHeures = 40f, hEntete = 24f;
        var nbJours = doc.Jours.Count;
        var lJour = (r.Width - colHeures) / nbJours;
        // Bande « Pause » fine ; les heures de cours se partagent tout le reste de la hauteur.
        const float hPause = 15f;
        var nbPauses = doc.Plages.Count(pl => pl.Pause);
        var hRang = (r.Height - hEntete - nbPauses * hPause) / Math.Max(1, doc.Plages.Count - nbPauses);
        var ys = new float[doc.Plages.Count + 1];
        ys[0] = r.Top + hEntete;
        for (var i = 0; i < doc.Plages.Count; i++) ys[i + 1] = ys[i] + (doc.Plages[i].Pause ? hPause : hRang);
        var cadre = new SKRoundRect(r, 9);

        c.Save();
        c.ClipRoundRect(cadre, antialias: true);
        Remplir(c, new SKRect(r.Left, r.Top, r.Right, r.Top + hEntete), SaugeTeinte);
        Remplir(c, new SKRect(r.Left, r.Top + hEntete, r.Left + colHeures, r.Bottom), Papier);
        using var trait = new SKPaint { Color = Filet, StrokeWidth = 0.7f, IsAntialias = true };
        using var demi = new SKPaint { Color = Filet.WithAlpha(140), StrokeWidth = 0.5f, IsAntialias = true, PathEffect = SKPathEffect.CreateDash([2f, 2f], 0) };
        for (var i = 0; i < doc.Plages.Count; i++)
        {
            var y = ys[i];
            if (i > 0) c.DrawLine(r.Left, y, r.Right, y, doc.Plages[i].DebutHeure ? trait : demi);
            if (doc.Plages[i].Pause)
            {
                Remplir(c, new SKRect(r.Left + colHeures, y, r.Right, ys[i + 1]), SKColor.Parse("#F3F1EC"));
                Texte(c, doc.Plages[i].LibellePause.ToUpperInvariant(), r.Left + colHeures + (r.Width - colHeures) / 2, y + 10.5f, p.SemiBold, 7.5f, Muted, SKTextAlign.Center, r.Width - colHeures, espacement: 1.2f);
            }
            else if (doc.Plages[i].DebutHeure)
                Texte(c, doc.Plages[i].Libelle, r.Left + colHeures / 2, y + 12, p.SemiBold, 8.5f, Muted, SKTextAlign.Center, colHeures - 4);
        }

        for (var j = 0; j <= nbJours; j++)
            c.DrawLine(r.Left + colHeures + j * lJour, r.Top, r.Left + colHeures + j * lJour, r.Bottom, trait);
        c.DrawLine(r.Left, r.Top + hEntete, r.Right, r.Top + hEntete, trait);
        for (var j = 0; j < nbJours; j++)
            Texte(c, doc.Jours[j].ToUpperInvariant(), r.Left + colHeures + (j + 0.5f) * lJour, r.Top + 16, p.Bold, 9f, SaugeFonce, SKTextAlign.Center, lJour - 6, espacement: 1f);

        var abregees = new HashSet<string>();
        foreach (var b in doc.Blocs)
        {
            var lVoie = lJour / b.NombreVoies;
            var x = r.Left + colHeures + b.Colonne * lJour + b.Voie * lVoie;
            DessinerBloc(c, b, p, new SKRect(x + 3, ys[b.LigneDebut] + 2.5f, x + lVoie - 3, ys[b.LigneDebut + b.NombreLignes] - 2.5f), doc.ModeClasse, abregees);
        }

        c.Restore();
        using var bord = new SKPaint { Color = Filet, StrokeWidth = 1f, Style = SKPaintStyle.Stroke, IsAntialias = true };
        c.DrawRoundRect(cadre, bord);
        return abregees;
    }

    /// <summary>Bloc arrondi : fond Teinte, barre Accent de 4 pt, texte Encre centré, dans l'ordre de l'écran : matière / enseignant
    /// (ou classe) / horaire / salle. Sans « … » tant que possible : tailles décroissantes (jamais sous 8,5 pt en A4), puis
    /// abréviations (SVT, A. Boubacar), puis on retire des lignes par priorité Matière > Horaire > Enseignant > Salle.</summary>
    private static void DessinerBloc(SKCanvas c, BlocEdt b, Polices p, SKRect r, bool modeClasse, HashSet<string> abregees)
    {
        var forme = new SKRoundRect(r, 5);
        c.Save();
        c.ClipRoundRect(forme, antialias: true);
        Remplir(c, r, SKColor.Parse(b.Couleurs.Teinte));
        Remplir(c, new SKRect(r.Left, r.Top, r.Left + 4, r.Bottom), SKColor.Parse(b.Couleurs.Accent));
        c.Restore();

        var encre = SKColor.Parse(b.Couleurs.Encre);
        var zone = new SKRect(r.Left + 7, r.Top + 2.5f, r.Right - 3, r.Bottom - 2.5f);
        var lignes = Composer(b, p, zone, modeClasse, encre);
        _journal?.Add((b, lignes.Select(l => l.Texte).ToArray()));
        if (lignes[0].Texte != b.Matiere && !b.Matiere.StartsWith(lignes[0].Texte + " ") && !b.Matiere.StartsWith(lignes[0].Texte + "-")) abregees.Add(b.Matiere);
        var y = zone.MidY - lignes.Sum(l => l.Taille * Interligne) / 2;
        foreach (var l in lignes)
        {
            y += l.Taille * Interligne;
            Texte(c, l.Texte, zone.MidX, y - l.Taille * 0.28f, l.Police, l.Taille, l.Couleur, SKTextAlign.Center, zone.Width);
        }
    }

    private const float Interligne = 1.16f;

    private static List<(string Texte, SKTypeface Police, float Taille, SKColor Couleur)> Composer(BlocEdt b, Polices p, SKRect zone, bool modeClasse, SKColor encre)
    {
        const float mini = 8.5f; // A4 ; l'A3 agrandit tout (≈ 12 pt).
        (float M, float I, float D)[] tailles = [(12f, 10f, 9.5f), (11f, 9.5f, 9f), (10f, 9f, 9f), (9.5f, 8.5f, 8.5f), (9f, 8.5f, 8.5f)];
        var matieres = new[] { b.Matiere, AbreviationsEdt.Matiere(b.Matiere) }.Distinct().ToList();
        var intervenants = new[] { b.Intervenant, modeClasse ? AbreviationsEdt.Personne(b.Intervenant) : b.Intervenant }.Distinct().ToList();
        var salle = string.IsNullOrWhiteSpace(b.Salle) ? null : b.Salle;
        // Jeux de lignes, du plus complet au plus réduit (on retire la salle, puis l'enseignant).
        (bool I, bool S)[] jeux = [(true, true), (true, false), (false, false)];
        foreach (var jeu in jeux)
            foreach (var matiere in matieres)
                foreach (var intervenant in intervenants)
                    foreach (var t in tailles)
                    {
                        var lignes = new List<(string, SKTypeface, float, SKColor)>();
                        bool Ajouter(string texte, SKTypeface police, float taille, int max, SKColor couleur)
                        {
                            if (Ajuster(texte, police, taille, mini, zone.Width, max) is not { } l) return false;
                            lignes.AddRange(l.Select(x => (x.Texte, police, x.Taille, couleur)));
                            return true;
                        }

                        if (!Ajouter(matiere, p.Bold, t.M, 2, encre)) continue;
                        if (jeu.I && !Ajouter(intervenant, p.Medium, t.I, 1, encre)) continue;
                        if (!Ajouter(b.Horaire, p.Regular, t.D, 1, encre.WithAlpha(215))) continue;
                        if (jeu.S && salle is not null && !Ajouter(salle, p.SemiBold, t.D, 1, encre.WithAlpha(215))) continue;
                        if (lignes.Sum(l => l.Item3 * Interligne) <= zone.Height) return lignes;
                    }

        // Bloc minuscule : la matière seule, abrégée, toujours écrite (au besoin avec « … »).
        return [(matieres[^1], p.Bold, mini, encre)];
    }

    /// <summary>Un texte dans une largeur : taille réduite jusqu'à <paramref name="mini"/>, puis coupé aux espaces/traits
    /// d'union sur au plus <paramref name="lignesMax"/> lignes ; null si rien ne tient sans couper un mot.</summary>
    private static List<(string Texte, float Taille)>? Ajuster(string texte, SKTypeface police, float taille, float mini, float largeur, int lignesMax)
    {
        for (var tl = taille; tl >= mini - 0.01f; tl -= 0.5f)
        {
            using var f = Font(police, tl);
            if (f.MeasureText(texte) <= largeur) return [(texte, tl)];
        }

        if (lignesMax < 2) return null;
        // Meilleure coupure : la plus équilibrée qui tient en deux lignes, à la plus grande taille possible.
        var coupures = Enumerable.Range(1, texte.Length - 1).Where(i => texte[i - 1] is ' ' or '-').OrderBy(i => Math.Abs(texte.Length / 2 - i)).ToList();
        for (var tl = taille; tl >= mini - 0.01f; tl -= 0.5f)
        {
            using var f = Font(police, tl);
            foreach (var i in coupures)
            {
                var (a, b) = (texte[..i].TrimEnd(), texte[i..].Trim());
                if (f.MeasureText(a) <= largeur && f.MeasureText(b) <= largeur) return [(a, tl), (b, tl)];
            }
        }

        return null;
    }

    private static float MesurerLegende(DocumentEmploiDuTemps doc, Polices p, float largeur, HashSet<string> abregees) =>
        DisposerLegende(doc, p, largeur, abregees).Select(x => x.Rect.Bottom).DefaultIfEmpty(0).Max();

    private const float HPastille = 19f;

    private static List<(SKRect Rect, string Texte, string Heures, LigneLegendeDocumentEdt? Ligne)> DisposerLegende(
        DocumentEmploiDuTemps doc, Polices p, float largeur, HashSet<string> abregees)
    {
        var resultat = new List<(SKRect, string, string, LigneLegendeDocumentEdt?)>();
        float x = 0, y = 0;
        using var fTexte = Font(p.Medium, 8.5f);
        using var fHeures = Font(p.Bold, 8.5f);
        void Ajouter(string texte, string heures, LigneLegendeDocumentEdt? ligne)
        {
            var l = Math.Min(largeur, 22 + fTexte.MeasureText(texte) + 8 + fHeures.MeasureText(heures) + 10);
            if (x > 0 && x + l > largeur) { x = 0; y += HPastille + 5; }
            resultat.Add((new SKRect(x, y, x + l, y + HPastille), texte, heures, ligne));
            x += l + 6;
        }

        foreach (var ligne in doc.Legende)
        {
            var abrege = abregees.Contains(ligne.Matiere) ? AbreviationsEdt.Matiere(ligne.Matiere) : ligne.Matiere;
            Ajouter($"{(abrege == ligne.Matiere ? ligne.Matiere : $"{abrege} : {ligne.Matiere}")} · {ligne.Intervenants}", ligne.HeuresAffichees, ligne);
        }
        Ajouter("Total", $"{doc.TotalHeures:0.##} h / semaine", null);
        return resultat;
    }

    private static void DessinerLegende(SKCanvas c, DocumentEmploiDuTemps doc, Polices p, float x0, float y0, float largeur, HashSet<string> abregees)
    {
        foreach (var (rect, texte, heures, ligne) in DisposerLegende(doc, p, largeur, abregees))
        {
            var r = new SKRect(x0 + rect.Left, y0 + rect.Top, x0 + rect.Right, y0 + rect.Bottom);
            var forme = new SKRoundRect(r, HPastille / 2);
            var teinte = ligne is null ? SaugeFonce : SKColor.Parse(ligne.Couleurs.Teinte);
            var encre = ligne is null ? Papier : SKColor.Parse(ligne.Couleurs.Encre);
            Remplir(c, forme, teinte);
            if (ligne is not null)
            {
                using var pastille = new SKPaint { Color = SKColor.Parse(ligne.Couleurs.Accent), IsAntialias = true };
                c.DrawCircle(r.Left + 10, r.MidY, 3.5f, pastille);
            }

            using var fHeures = Font(p.Bold, 8.5f);
            var lHeures = fHeures.MeasureText(heures);
            var xT = r.Left + (ligne is null ? 10 : 18);
            Texte(c, texte, xT, r.MidY + 3, p.Medium, 8.5f, encre, SKTextAlign.Left, r.Right - 10 - lHeures - 8 - xT);
            Texte(c, heures, r.Right - 10, r.MidY + 3, p.Bold, 8.5f, encre, SKTextAlign.Right, lHeures + 1);
        }
    }

    /// <summary>Une ligne de texte ; si elle dépasse <paramref name="largeurMax"/>, elle est coupée et finit par « … ».</summary>
    private static void Texte(SKCanvas c, string texte, float x, float y, SKTypeface police, float taille, SKColor couleur,
        SKTextAlign alignement, float largeurMax, float espacement = 0)
    {
        using var font = Font(police, taille);
        using var paint = new SKPaint { Color = couleur, IsAntialias = true };
        if (espacement > 0)
        {
            // Capitales espacées : dessinées lettre à lettre.
            var largeur = texte.Sum(ch => font.MeasureText(ch.ToString()) + espacement) - espacement;
            if (largeur <= largeurMax)
            {
                var xd = alignement switch { SKTextAlign.Center => x - largeur / 2, SKTextAlign.Right => x - largeur, _ => x };
                foreach (var ch in texte)
                {
                    c.DrawText(ch.ToString(), xd, y, SKTextAlign.Left, font, paint);
                    xd += font.MeasureText(ch.ToString()) + espacement;
                }

                return;
            }
        }

        c.DrawText(Ellipse(texte, font, largeurMax), x, y, alignement, font, paint);
    }

    /// <summary>Métriques linéaires, sans hinting : les mesures sont celles du PDF, pas celles de l'écran.</summary>
    private static SKFont Font(SKTypeface police, float taille) =>
        new(police, taille) { Subpixel = true, LinearMetrics = true, Hinting = SKFontHinting.None, Edging = SKFontEdging.Antialias };

    internal static string Ellipse(string texte, SKFont font, float largeurMax)
    {
        if (font.MeasureText(texte) <= largeurMax) return texte;
        for (var n = texte.Length - 1; n > 0; n--)
        {
            var essai = texte[..n].TrimEnd() + "…";
            if (font.MeasureText(essai) <= largeurMax) return essai;
        }

        return "…";
    }

    private static void Remplir(SKCanvas c, SKRoundRect r, SKColor couleur)
    {
        using var paint = new SKPaint { Color = couleur, IsAntialias = true };
        c.DrawRoundRect(r, paint);
    }

    private static void Remplir(SKCanvas c, SKRect r, SKColor couleur)
    {
        using var paint = new SKPaint { Color = couleur, IsAntialias = true };
        c.DrawRect(r, paint);
    }

    /// <summary>Image centrée dans le cadre, proportions conservées.</summary>
    private static void DessinerImage(SKCanvas c, SKImage image, SKRect cadre)
    {
        var e = Math.Min(cadre.Width / image.Width, cadre.Height / image.Height);
        var (w, h) = (image.Width * e, image.Height * e);
        c.DrawImage(image, new SKRect(cadre.MidX - w / 2, cadre.MidY - h / 2, cadre.MidX + w / 2, cadre.MidY + h / 2),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
    }

    /// <summary>Public Sans, lue dans les ressources de l'application (Assets/Fonts) ; repli sur la police du système si
    /// les ressources ne sont pas accessibles.</summary>
    private sealed class Polices : IDisposable
    {
        public SKTypeface Regular { get; } = Charger("PublicSans-Regular.otf", SKFontStyle.Normal);
        public SKTypeface Medium { get; } = Charger("PublicSans-Medium.otf", SKFontStyle.Normal);
        public SKTypeface SemiBold { get; } = Charger("PublicSans-SemiBold.otf", SKFontStyle.Bold);
        public SKTypeface Bold { get; } = Charger("PublicSans-Bold.otf", SKFontStyle.Bold);

        private static SKTypeface Charger(string fichier, SKFontStyle repli)
        {
            try
            {
                using var flux = typeof(GenerateurPdfEmploiDuTemps).Assembly.GetManifestResourceStream($"GenieSoft.Client.Polices.{fichier}");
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
