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

    public const string CleDroits = "droits_synchronisation";

    /// <summary>Le serveur n'envoie que les tables permises et fait pourtant avancer le curseur : ce que le poste a sauté avec des
    /// droits réduits (ex. administrateur passé comptable) n'arriverait jamais. On garde donc les droits communs à tous les tirages
    /// faits jusqu'au curseur ; si la session en a un de plus, le curseur repart de 0 (re-tirage complet, fusion sans doublon).
    /// Rend le curseur à utiliser.</summary>
    public static async Task<long> AjusterAuxDroitsAsync(GenieSoftLocalDbContext contexte, IReadOnlyCollection<string> droits, CancellationToken ct)
    {
        var curseur = await LireAsync(contexte, ct);
        var parametre = await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == CleDroits, ct);
        var actuels = droits.ToHashSet(StringComparer.Ordinal);
        // Poste déjà synchronisé avant ce suivi : droits inconnus, on re-tire une fois pour être sûr.
        var tires = parametre is null ? null : parametre.Valeur.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var repartir = curseur > 0 && (tires is null || !actuels.IsSubsetOf(tires));
        if (repartir) curseur = 0;
        var retenus = string.Join('\n', (curseur == 0 || tires is null ? actuels : tires.Intersect(actuels)).Order(StringComparer.Ordinal));

        if (parametre is null) contexte.ParametresLocaux.Add(new ParametreLocal(CleDroits, retenus));
        else parametre.ChangerValeur(retenus);
        if (repartir && await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == Cle, ct) is { } c)
            c.ChangerValeur("0");
        await contexte.SaveChangesAsync(ct);
        return curseur;
    }

    private static long Analyser(string? valeur) =>
        long.TryParse(valeur, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) && v > 0 ? v : 0;
}
