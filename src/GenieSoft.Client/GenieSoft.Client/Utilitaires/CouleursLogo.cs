using System;
using System.Collections.Generic;
using System.Linq;
using SkiaSharp;

namespace GenieSoft.Client.Utilitaires;

/// <summary>
/// Les couleurs franches du logo de l'école (RAPPORT.md §230), proposées pour la carte à côté des douze teintes conseillées : l'école choisit sa
/// couleur sans connaître de code. Le transparent, le blanc, le noir et les gris sont ignorés ; les teintes proches se regroupent ; une tache de
/// moins de 3 % du logo ne compte pas ; la plus présente d'abord.
/// </summary>
public static class CouleursLogo
{
    /// <summary>Jusqu'à <paramref name="maximum"/> couleurs « #RRGGBB » du logo (data URI PNG, JPG ou WEBP) ; aucune si l'image est absente ou
    /// illisible.</summary>
    public static IReadOnlyList<string> Extraire(string? logo, int maximum = 3)
    {
        var virgule = logo?.IndexOf(',') ?? -1;
        if (logo is null || virgule < 0) return [];

        SKBitmap? image;
        try
        {
            image = SKBitmap.Decode(Convert.FromBase64String(logo[(virgule + 1)..]));
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException) // SkiaSharp 3 lève ArgumentNullException sur des octets illisibles
        {
            return [];
        }

        if (image is null) return [];
        using (image)
        {
            // 48 px de côté suffisent : on compte des surfaces, pas des détails.
            var echelle = Math.Min(1.0, 48.0 / Math.Max(image.Width, image.Height));
            using var petite = echelle < 1
                ? image.Resize(new SKImageInfo(Math.Max(1, (int)(image.Width * echelle)), Math.Max(1, (int)(image.Height * echelle))),
                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None))
                : image.Copy();

            var groupes = new Dictionary<int, (int N, long R, long G, long B)>();
            for (var y = 0; y < petite.Height; y++)
            {
                for (var x = 0; x < petite.Width; x++)
                {
                    var p = petite.GetPixel(x, y);
                    p.ToHsl(out _, out var saturation, out var luminosite);
                    if (p.Alpha < 200 || saturation < 25 || luminosite < 10 || luminosite > 90) continue;

                    var cle = (p.Red >> 5) << 6 | (p.Green >> 5) << 3 | (p.Blue >> 5);
                    groupes.TryGetValue(cle, out var g);
                    groupes[cle] = (g.N + 1, g.R + p.Red, g.G + p.Green, g.B + p.Blue);
                }
            }

            var total = groupes.Values.Sum(g => g.N);
            var retenues = new List<(int R, int G, int B)>();
            foreach (var g in groupes.Values.OrderByDescending(g => g.N))
            {
                if (g.N < total * 0.03 || retenues.Count == maximum) break;
                var couleur = ((int)(g.R / g.N), (int)(g.G / g.N), (int)(g.B / g.N));
                if (retenues.All(r => Distance(r, couleur) >= 80)) retenues.Add(couleur);
            }

            return retenues.Select(c => $"#{c.Item1:X2}{c.Item2:X2}{c.Item3:X2}").ToList();
        }
    }

    private static double Distance((int R, int G, int B) a, (int R, int G, int B) b) =>
        Math.Sqrt((a.R - b.R) * (a.R - b.R) + (a.G - b.G) * (a.G - b.G) + (a.B - b.B) * (a.B - b.B));
}
