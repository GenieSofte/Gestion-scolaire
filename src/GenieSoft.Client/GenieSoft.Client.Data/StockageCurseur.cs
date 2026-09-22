using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>
/// Persiste le curseur de synchronisation dans <c>parametre_local</c> pour
/// qu'un redémarrage de l'application ne re-tire pas tout l'historique.
/// Le curseur ne recule jamais et une valeur illisible se lit comme 0.
/// </summary>
public static class StockageCurseur
{
    public const string Cle = "curseur_synchronisation";

    public static async Task<long> LireAsync(GenieSoftLocalDbContext contexte, CancellationToken ct)
    {
        var parametre = await contexte.ParametresLocaux.AsNoTracking().SingleOrDefaultAsync(p => p.Cle == Cle, ct);
        return Analyser(parametre?.Valeur);
    }

    public static async Task EcrireAsync(GenieSoftLocalDbContext contexte, long curseur, CancellationToken ct)
    {
        var parametre = await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == Cle, ct);
        if (parametre is null)
        {
            contexte.ParametresLocaux.Add(new ParametreLocal(Cle, curseur.ToString(CultureInfo.InvariantCulture)));
        }
        else
        {
            var retenu = Math.Max(Analyser(parametre.Valeur), curseur);
            parametre.ChangerValeur(retenu.ToString(CultureInfo.InvariantCulture));
        }

        await contexte.SaveChangesAsync(ct);
    }

    private static long Analyser(string? valeur) =>
        long.TryParse(valeur, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : 0;
}
