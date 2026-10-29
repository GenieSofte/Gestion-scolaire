using System;
using System.Collections.Generic;
using System.Linq;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using SkiaSharp;

namespace GenieSoft.Client.Utilitaires;

/// <summary>Une signature ou un cachet prêts à enregistrer (PNG au fond transparent), ou la raison claire du refus.</summary>
public sealed record ResultatVisuelOfficiel(byte[]? Png, string? Erreur)
{
    public static ResultatVisuelOfficiel Refuse(string erreur) => new(null, erreur);
}

/// <summary>
/// Prépare la signature ou le cachet photographiés ou scannés (RAPPORT.md §127.5, lot 4 ; retrait du fond refait au §149), avant qu'ils n'atteignent le
/// ViewModel. Tout se fait sur le poste, hors ligne : une signature ne quitte jamais l'établissement pour être « nettoyée ».
/// <list type="bullet">
/// <item>5 Mo au plus, type reconnu d'après les octets (PNG ou JPEG), fichier complet (piège du §93 : le décodeur accepte un fichier tronqué) ;</item>
/// <item>dimensions lues dans l'en-tête et bornées AVANT le décodage (une image de quelques Ko peut annoncer des milliards de pixels) ;</item>
/// <item>éclairage égalisé (ombres, papier gris ou jauni), puis encre reconnue à sa noirceur OU à sa couleur, avec un seuil calculé pour chaque image
/// (Otsu) : un stylo bleu clair ou un cachet violet pâle restent pleins ;</item>
/// <item>couleur d'encre « dé-mélangée » du papier sur les bords du trait, taches isolées et bord de feuille retirés ;</item>
/// <item>contrôle de qualité : photo trop sombre, trait trop petit ou coupé, papier ligné, chacun avec son message ;</item>
/// <item>recadrage au trait, puis <see cref="VisuelOfficiel.DimensionMax"/> px au plus de côté (net à l'impression) ;</item>
/// <item>réencodage en PNG : métadonnées (EXIF, position GPS) et tout contenu caché dans le fichier disparaissent.</item>
/// </list>
/// Une image déjà transparente est d'abord posée sur du blanc puis traitée de la même façon : « Nettoyer à nouveau » une image enregistrée
/// passe par le même chemin. Vit dans le projet Client parce que le décodage d'image est une dépendance de plateforme (même raison que
/// <see cref="PreparateurLogo"/>).
/// </summary>
public static class TraitementVisuelOfficiel
{
    /// <summary>Poids maximal du fichier choisi : 5 Mo.</summary>
    public const int TailleMaxOctets = 5_000_000;

    /// <summary>Au-delà, l'image n'est pas décodée (une photo de téléphone fait 12 à 50 millions de pixels).</summary>
    private const long PixelsMax = 60_000_000;

    /// <summary>Taille de travail : une photo est d'abord ramenée à ce côté maximal (assez pour 1 200 px nets en sortie, rapide sur un petit poste).</summary>
    private const int CoteTravail = 2400;

    /// <summary>Un pixel compte dans le recadrage dès cette opacité (sur 255).</summary>
    private const byte AlphaTrait = 32;

    /// <summary>Plancher du seuil d'encre (sur 255) : en dessous, une variation de papier n'est jamais prise pour de l'encre.</summary>
    private const int SeuilMin = 40;

    /// <summary>Le trait doit mesurer au moins ce côté (en pixels de l'image d'origine ramenée à la taille de travail).</summary>
    private const int TraitMin = 60;

    public static ResultatVisuelOfficiel Traiter(byte[] contenu, TypeVisuelOfficiel type)
    {
        var de = type == TypeVisuelOfficiel.Cachet ? "du cachet" : "de la signature";
        var le = VisuelOfficiel.Designation(type);
        if (contenu.Length > TailleMaxOctets)
            return ResultatVisuelOfficiel.Refuse($"L'image {de} est trop lourde : 5 Mo au plus. Réduisez-la ou scannez-la à 300 ppp.");
        if (!EstPngOuJpeg(contenu))
            return ResultatVisuelOfficiel.Refuse(
                $"Ce fichier n'est pas une image PNG ou JPEG : photographiez ou scannez {le}, puis choisissez l'image obtenue.");
        if (!PreparateurLogo.ContenuComplet(contenu))
            return ResultatVisuelOfficiel.Refuse($"L'image {de} est incomplète (copie interrompue ?) : choisissez de nouveau le fichier.");

        try
        {
            using var codec = SKCodec.Create(new SKMemoryStream(contenu));
            if (codec is null)
                return ResultatVisuelOfficiel.Refuse($"L'image {de} est illisible : choisissez une image PNG ou JPEG valide.");
            if ((long)codec.Info.Width * codec.Info.Height > PixelsMax)
                return ResultatVisuelOfficiel.Refuse($"L'image {de} est trop grande : réduisez-la à moins de 60 millions de pixels, puis réessayez.");

            var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            using var decodee = new SKBitmap(info);
            var etat = codec.GetPixels(info, decodee.GetPixels());
            if (etat is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
                return ResultatVisuelOfficiel.Refuse($"L'image {de} est illisible : choisissez une image PNG ou JPEG valide.");

            using var source = Reduire(decodee, CoteTravail);
            var analyse = RetirerFond(source);
            if (analyse.Cadre is not { } rect)
                return ResultatVisuelOfficiel.Refuse(
                    $"Aucun trait n'a été trouvé sur l'image {de} : photographiez-la nettement, sur une feuille blanche, puis réessayez.");
            if (MessageQualite(analyse, source.Width, source.Height, type) is { } refus)
                return ResultatVisuelOfficiel.Refuse(refus);

            using var recadree = new SKBitmap(new SKImageInfo(rect.Width, rect.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul));
            if (!source.ExtractSubset(recadree, rect))
                return ResultatVisuelOfficiel.Refuse($"L'image {de} n'a pas pu être préparée : réessayez.");

            using var finale = Reduire(recadree, VisuelOfficiel.DimensionMax);
            using var image = SKImage.FromBitmap(finale);
            using var png = image.Encode(SKEncodedImageFormat.Png, 100);
            return new ResultatVisuelOfficiel(png.ToArray(), null);
        }
        catch (Exception)
        {
            return ResultatVisuelOfficiel.Refuse($"L'image {de} est illisible : choisissez une image PNG ou JPEG valide.");
        }
    }

    /// <summary>L'image choisie, réduite à 600 px en PNG, pour l'aperçu « Avant » : jamais enregistrée, seulement montrée. Null si illisible.</summary>
    public static byte[]? ApercuOriginal(byte[] contenu)
    {
        try
        {
            if (contenu.Length > TailleMaxOctets || !EstPngOuJpeg(contenu)) return null;
            using var codec = SKCodec.Create(new SKMemoryStream(contenu));
            if (codec is null || (long)codec.Info.Width * codec.Info.Height > PixelsMax) return null;
            using var decodee = SKBitmap.Decode(codec);
            if (decodee is null) return null;
            using var reduite = Reduire(decodee, 600);
            using var image = SKImage.FromBitmap(reduite);
            using var png = image.Encode(SKEncodedImageFormat.Png, 100);
            return png.ToArray();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool EstPngOuJpeg(ReadOnlySpan<byte> contenu) =>
        (contenu.Length >= 8 && contenu[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        || (contenu.Length >= 3 && contenu[0] == 0xFF && contenu[1] == 0xD8 && contenu[2] == 0xFF);

    /// <summary>Ce que le retrait du fond a mesuré, pour le contrôle de qualité.</summary>
    private sealed record Analyse(SKRectI? Cadre, double PartEncre, bool ToucheLeBord, int LignesRegulieres, double PartPapierSombre);

    /// <summary>Refus d'une image inutilisable plutôt qu'un mauvais résultat enregistré ; null si l'image est bonne.</summary>
    private static string? MessageQualite(Analyse analyse, int largeur, int hauteur, TypeVisuelOfficiel type)
    {
        var sujet = type == TypeVisuelOfficiel.Cachet ? "Le cachet" : "La signature";
        var le = VisuelOfficiel.Designation(type);
        if (analyse.LignesRegulieres >= 3)
            return $"Le papier ligné ou quadrillé gêne le nettoyage : {(type == TypeVisuelOfficiel.Cachet ? "apposez le cachet" : "signez")} sur une feuille blanche unie, puis reprenez la photo.";
        if (analyse.PartEncre > 0.35 || analyse.PartPapierSombre > 0.2)
            return $"La photo est trop sombre ou le fond n'est pas uni : {le} n'a pas pu être séparé{(type == TypeVisuelOfficiel.Cachet ? "" : "e")} du papier. Reprenez-la à la lumière du jour, sans ombre sur la feuille.";
        var cadre = analyse.Cadre!.Value;
        if (Math.Max(cadre.Width, cadre.Height) < TraitMin && Math.Max(largeur, hauteur) > TraitMin * 4)
            return $"{sujet} est trop petit{(type == TypeVisuelOfficiel.Cachet ? "" : "e")} sur la photo : approchez-vous pour {(type == TypeVisuelOfficiel.Cachet ? "qu'il" : "qu'elle")} occupe presque toute l'image.";
        if (analyse.ToucheLeBord)
            return $"{sujet} touche le bord de la photo : {(type == TypeVisuelOfficiel.Cachet ? "il" : "elle")} est sans doute coupé{(type == TypeVisuelOfficiel.Cachet ? "" : "e")}. Reprenez la photo en laissant une marge tout autour.";
        return null;
    }

    /// <summary>
    /// Rend le papier transparent et garde l'encre :
    /// <list type="number">
    /// <item>image posée sur du blanc (une image déjà transparente repasse par le même chemin) ;</item>
    /// <item>teinte du papier estimée par blocs (les pixels les plus clairs de chaque bloc), lissée entre blocs, puis chaque pixel divisé par
    /// cette teinte : ombres et papier gris redeviennent blancs ;</item>
    /// <item>« encre » = noirceur ou couleur (écart au gris), seuil d'Otsu calculé sur l'image, transition douce autour du seuil ;</item>
    /// <item>couleur de l'encre dé-mélangée du blanc sur les bords du trait (bords nets, sans halo clair) ;</item>
    /// <item>taches isolées et bords de feuille retirés.</item>
    /// </list>
    /// </summary>
    private static Analyse RetirerFond(SKBitmap bitmap)
    {
        int l = bitmap.Width, h = bitmap.Height, n = l * h;
        var pixels = bitmap.Pixels;

        // 1. Sur du blanc.
        var r = new float[n];
        var g = new float[n];
        var b = new float[n];
        for (var i = 0; i < n; i++)
        {
            var p = pixels[i];
            var a = p.Alpha / 255f;
            r[i] = p.Red * a + 255 * (1 - a);
            g[i] = p.Green * a + 255 * (1 - a);
            b[i] = p.Blue * a + 255 * (1 - a);
        }

        // 2. Teinte du papier par blocs, interpolée.
        var bloc = Math.Max(16, Math.Min(l, h) / 12);
        int bx = (l + bloc - 1) / bloc, by = (h + bloc - 1) / bloc;
        var papier = new (float R, float G, float B)[bx * by];
        var lum = new List<(float L, int I)>(bloc * bloc);
        for (var j = 0; j < by; j++)
        {
            for (var k = 0; k < bx; k++)
            {
                lum.Clear();
                for (var y = j * bloc; y < Math.Min(h, (j + 1) * bloc); y++)
                    for (var x = k * bloc; x < Math.Min(l, (k + 1) * bloc); x++)
                    {
                        var i = y * l + x;
                        lum.Add((0.299f * r[i] + 0.587f * g[i] + 0.114f * b[i], i));
                    }

                lum.Sort((u, v) => v.L.CompareTo(u.L));
                var garde = Math.Max(1, lum.Count / 5); // les 20 % les plus clairs : du papier, même dans un bloc chargé d'encre
                float sr = 0, sg = 0, sb = 0;
                for (var q = 0; q < garde; q++) { var i = lum[q].I; sr += r[i]; sg += g[i]; sb += b[i]; }
                papier[j * bx + k] = (Math.Max(sr / garde, 1), Math.Max(sg / garde, 1), Math.Max(sb / garde, 1));
            }
        }

        // Papier trop sombre (main, table ou nuit devant l'objectif) : l'égalisation le blanchirait sans rien révéler.
        var partPapierSombre = papier.Count(p => 0.299f * p.R + 0.587f * p.G + 0.114f * p.B < 100) / (double)papier.Length;

        var encre = new byte[n];
        var histogramme = new int[256];
        for (var y = 0; y < h; y++)
        {
            var fy = Math.Clamp((y + 0.5f) / bloc - 0.5f, 0, by - 1);
            int y0 = (int)fy, y1 = Math.Min(y0 + 1, by - 1);
            var ty = fy - y0;
            for (var x = 0; x < l; x++)
            {
                var fx = Math.Clamp((x + 0.5f) / bloc - 0.5f, 0, bx - 1);
                int x0 = (int)fx, x1 = Math.Min(x0 + 1, bx - 1);
                var tx = fx - x0;
                var p00 = papier[y0 * bx + x0];
                var p01 = papier[y0 * bx + x1];
                var p10 = papier[y1 * bx + x0];
                var p11 = papier[y1 * bx + x1];
                float Mel(float a, float c, float d, float e) => (a * (1 - tx) + c * tx) * (1 - ty) + (d * (1 - tx) + e * tx) * ty;
                var i = y * l + x;
                r[i] = Math.Min(255, r[i] / Mel(p00.R, p01.R, p10.R, p11.R) * 255);
                g[i] = Math.Min(255, g[i] / Mel(p00.G, p01.G, p10.G, p11.G) * 255);
                b[i] = Math.Min(255, b[i] / Mel(p00.B, p01.B, p10.B, p11.B) * 255);

                // 3. Noirceur ou couleur : un violet pâle est peu sombre mais très coloré.
                var noirceur = 255 - (0.299f * r[i] + 0.587f * g[i] + 0.114f * b[i]);
                var couleur = Math.Max(r[i], Math.Max(g[i], b[i])) - Math.Min(r[i], Math.Min(g[i], b[i]));
                var valeur = (byte)Math.Clamp(Math.Max(noirceur, couleur * 1.2f), 0, 255);
                encre[i] = valeur;
                histogramme[valeur]++;
            }
        }

        var seuil = Math.Max(SeuilMin, Otsu(histogramme, n));
        float bas = seuil * 0.6f, haut = Math.Min(255, seuil * 1.4f);

        var alpha = new byte[n];
        var nbEncre = 0;
        for (var i = 0; i < n; i++)
        {
            var a = Math.Clamp((encre[i] - bas) / (haut - bas), 0, 1);
            alpha[i] = (byte)Math.Round(a * 255);
            if (alpha[i] >= 128) nbEncre++;
        }

        // 5. Taches et bords de feuille, puis lignes régulières (papier ligné).
        var lignes = RetirerParasites(alpha, l, h);

        int gauche = int.MaxValue, hautCadre = int.MaxValue, droite = -1, basCadre = -1;
        for (var i = 0; i < n; i++)
        {
            var a = alpha[i];
            if (a == 0)
            {
                pixels[i] = new SKColor(255, 255, 255, 0);
                continue;
            }

            // 4. Couleur d'encre dé-mélangée : observé = encre × a + blanc × (1 − a).
            var fa = a / 255f;
            byte De(float c) => (byte)Math.Clamp((c - 255 * (1 - fa)) / fa, 0, 255);
            pixels[i] = new SKColor(De(r[i]), De(g[i]), De(b[i]), a);
            if (a < AlphaTrait) continue;
            int x = i % l, y = i / l;
            gauche = Math.Min(gauche, x);
            droite = Math.Max(droite, x);
            hautCadre = Math.Min(hautCadre, y);
            basCadre = Math.Max(basCadre, y);
        }

        bitmap.Pixels = pixels;
        var part = (double)nbEncre / n;
        if (droite < 0) return new Analyse(null, part, false, lignes, partPapierSombre);

        var touche = gauche <= 1 || hautCadre <= 1 || droite >= l - 2 || basCadre >= h - 2;
        const int marge = 4;
        var cadre = new SKRectI(
            Math.Max(0, gauche - marge), Math.Max(0, hautCadre - marge), Math.Min(l, droite + 1 + marge), Math.Min(h, basCadre + 1 + marge));
        return new Analyse(cadre, part, touche, lignes, partPapierSombre);
    }

    /// <summary>Seuil d'Otsu : la valeur qui sépare le mieux les deux populations (papier, encre) de l'histogramme.</summary>
    private static int Otsu(int[] histogramme, int total)
    {
        double somme = 0;
        for (var v = 0; v < 256; v++) somme += v * (double)histogramme[v];
        double sommeFond = 0, meilleur = -1;
        int poidsFond = 0, seuil = 0;
        for (var v = 0; v < 256; v++)
        {
            poidsFond += histogramme[v];
            if (poidsFond == 0) continue;
            var poidsEncre = total - poidsFond;
            if (poidsEncre == 0) break;
            sommeFond += v * (double)histogramme[v];
            var moyenneFond = sommeFond / poidsFond;
            var moyenneEncre = (somme - sommeFond) / poidsEncre;
            var variance = (double)poidsFond * poidsEncre * (moyenneFond - moyenneEncre) * (moyenneFond - moyenneEncre);
            if (variance > meilleur) { meilleur = variance; seuil = v; }
        }

        return seuil;
    }

    /// <summary>Efface les petites taches (poussière, grain) et les longues bandes minces collées au bord (bord de feuille, ombre de la table) ;
    /// rend le nombre de lignes fines et régulières qui traversent l'image (papier ligné), sans les effacer : le contrôle de qualité le signale.</summary>
    private static int RetirerParasites(byte[] alpha, int l, int h)
    {
        var etiquette = new int[alpha.Length];
        var pile = new Stack<int>();
        var membres = new List<int>();
        var composants = new List<(List<int> Pixels, int X0, int Y0, int X1, int Y1)>();
        var totalEncre = 0;
        for (var depart = 0; depart < alpha.Length; depart++)
        {
            if (alpha[depart] < AlphaTrait || etiquette[depart] != 0) continue;
            membres = new List<int>();
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
            etiquette[depart] = composants.Count + 1;
            pile.Push(depart);
            while (pile.Count > 0)
            {
                var i = pile.Pop();
                membres.Add(i);
                int x = i % l, y = i / l;
                x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                foreach (var v in new[] { x > 0 ? i - 1 : -1, x < l - 1 ? i + 1 : -1, y > 0 ? i - l : -1, y < h - 1 ? i + l : -1 })
                {
                    if (v < 0 || alpha[v] < AlphaTrait || etiquette[v] != 0) continue;
                    etiquette[v] = composants.Count + 1;
                    pile.Push(v);
                }
            }

            totalEncre += membres.Count;
            composants.Add((membres, x0, y0, x1, y1));
        }

        var tache = Math.Max(6, totalEncre / 500);
        var lignes = 0;
        foreach (var (pixelsComposant, x0, y0, x1, y1) in composants)
        {
            int largeur = x1 - x0 + 1, hauteur = y1 - y0 + 1;
            var densite = (double)pixelsComposant.Count / (largeur * (double)hauteur);
            var bord = x0 <= 1 || y0 <= 1 || x1 >= l - 2 || y1 >= h - 2;
            // Bande de bord : une bande mince collée au bord qu'elle longe (bord de feuille, ombre de la table) — pas une ligne qui le traverse.
            var bandeDeBord = (largeur > l * 0.5 && hauteur < h * 0.08 && (y0 <= 1 || y1 >= h - 2))
                || (hauteur > h * 0.5 && largeur < l * 0.08 && (x0 <= 1 || x1 >= l - 2));
            if (largeur > l * 0.6 && hauteur < h * 0.03 && !bandeDeBord) lignes++;
            if (pixelsComposant.Count < tache || bandeDeBord || (bord && densite < 0.02))
                foreach (var i in pixelsComposant) alpha[i] = 0;
        }

        return lignes;
    }

    /// <summary><paramref name="coteMax"/> px au plus de côté, proportions gardées ; une copie à l'identique si l'image est déjà assez petite.</summary>
    private static SKBitmap Reduire(SKBitmap bitmap, int coteMax)
    {
        var cote = Math.Max(bitmap.Width, bitmap.Height);
        var ratio = cote > coteMax ? (double)coteMax / cote : 1.0;
        var cible = new SKImageInfo(
            Math.Max(1, (int)Math.Round(bitmap.Width * ratio)), Math.Max(1, (int)Math.Round(bitmap.Height * ratio)),
            SKColorType.Rgba8888, SKAlphaType.Unpremul);
        return bitmap.Resize(cible, new SKSamplingOptions(SKCubicResampler.Mitchell));
    }
}
