using System.Collections.Generic;
using System.Linq;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>
/// La chasse (largeur d'avance) des caractères de Public Sans, en millièmes de cadratin, en demi-gras et en gras : les valeurs et le nom de la carte
/// scolaire (RAPPORT.md §127.6-A). La carte est dessinée sans crénage, comme la maquette : la largeur d'un texte est alors exactement la somme des
/// chasses de ses caractères, ce qui permet au constructeur, fonction pure, de savoir sans écran si un nom tient sur sa ligne.
/// Relevées dans Assets/Fonts/PublicSans-SemiBold.otf et PublicSans-Bold.otf (mise en page simple, sans crénage) pour les caractères 32 à 126 et
/// 160 à 255, puis « ŒœŸ‘’‚“”„–—•…‹›€ ». Un caractère absent de la table compte pour un cadratin entier : un texte inattendu est réduit plutôt
/// que coupé.
/// </summary>
public static class ChassePublicSans
{
    private static readonly string Caracteres = string.Concat(
        Enumerable.Range(32, 95).Concat(Enumerable.Range(160, 96)).Select(c => (char)c)) + "ŒœŸ‘’‚“”„–—•…‹›€";

    private static readonly ushort[] DemiGras =
    [
        234, 268, 455, 610, 671, 923, 750, 255, 320, 324, 437, 573, 261, 386, 250, 368, 630, 419, 618, 649,
        644, 659, 643, 615, 661, 643, 250, 261, 563, 573, 563, 529, 829, 719, 678, 705, 708, 629, 605, 747,
        768, 297, 396, 701, 578, 903, 770, 749, 645, 762, 687, 682, 606, 714, 690, 962, 704, 640, 655, 322,
        368, 322, 479, 537, 243, 560, 603, 546, 603, 572, 397, 626, 585, 258, 277, 572, 317, 882, 586, 571,
        602, 602, 403, 518, 404, 589, 513, 785, 577, 551, 489, 359, 266, 360, 592, 234, 269, 553, 632, 561,
        638, 266, 503, 343, 825, 408, 479, 573, 386, 547, 364, 469, 573, 381, 415, 243, 596, 581, 246, 254,
        249, 405, 496, 813, 886, 941, 532, 719, 719, 719, 719, 719, 719, 1010, 705, 629, 629, 629, 629, 297,
        297, 297, 297, 730, 770, 749, 749, 749, 749, 749, 560, 765, 714, 714, 714, 714, 640, 667, 610, 560,
        560, 560, 560, 560, 560, 914, 546, 572, 572, 572, 572, 255, 255, 255, 347, 571, 586, 571, 571, 571,
        571, 571, 573, 600, 589, 589, 589, 589, 551, 598, 551, 1123, 941, 640, 252, 248, 261, 452, 447, 465,
        576, 1134, 337, 837, 295, 295, 628,
    ];

    private static readonly ushort[] Gras =
    [
        226, 282, 480, 616, 681, 939, 784, 261, 333, 337, 473, 589, 277, 393, 270, 381, 645, 428, 635, 665,
        656, 675, 661, 626, 671, 659, 270, 279, 578, 589, 578, 535, 828, 727, 685, 718, 720, 635, 614, 759,
        770, 308, 402, 717, 578, 918, 782, 761, 653, 773, 696, 692, 616, 724, 704, 969, 717, 668, 670, 337,
        381, 337, 484, 553, 264, 567, 609, 547, 609, 577, 397, 629, 593, 267, 289, 580, 329, 896, 593, 576,
        607, 607, 412, 527, 417, 595, 521, 789, 588, 563, 497, 385, 269, 384, 612, 226, 283, 561, 648, 578,
        659, 269, 513, 381, 831, 407, 500, 589, 393, 553, 393, 474, 589, 392, 425, 264, 604, 599, 259, 273,
        257, 403, 511, 831, 902, 960, 544, 727, 727, 727, 727, 727, 727, 1040, 718, 635, 635, 635, 635, 308,
        308, 308, 308, 749, 782, 761, 761, 761, 761, 761, 577, 776, 724, 724, 724, 724, 668, 681, 627, 567,
        567, 567, 567, 567, 567, 914, 547, 577, 577, 577, 577, 265, 265, 265, 384, 576, 593, 576, 576, 576,
        576, 576, 589, 612, 595, 595, 595, 595, 563, 604, 563, 1127, 934, 668, 263, 262, 277, 480, 478, 499,
        593, 1149, 353, 895, 309, 309, 652,
    ];

    private static readonly Dictionary<char, int> Index = Caracteres.Select((c, i) => (c, i)).ToDictionary(p => p.c, p => p.i);

    /// <summary>La largeur du texte, en cadratins (multipliée par le corps, elle donne la largeur en points).</summary>
    public static double LargeurEm(string texte, bool gras)
    {
        var table = gras ? Gras : DemiGras;
        return texte.Sum(c => Index.TryGetValue(c, out var i) ? table[i] : 1000) / 1000.0;
    }
}
