using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>
/// Persiste localement le dernier statut de licence confirmé en ligne (voir
/// ConnexionViewModel) dans <c>parametre_local</c>, pour la tolérance hors-ligne de 14
/// jours (docs/superpowers/specs/2026-10-12-licence-appareil-design.md) — même patron
/// que StockageCurseur pour le curseur de synchronisation.
/// </summary>
public static class StockageLicence
{
    public const string CleStatut = "licence_statut";
    public const string CleDerniereConfirmation = "licence_derniere_confirmation";

    public static async Task<(string? Statut, DateTime? DerniereConfirmation)> LireAsync(GenieSoftLocalDbContext contexte, CancellationToken ct)
    {
        var statut = await contexte.ParametresLocaux.AsNoTracking().SingleOrDefaultAsync(p => p.Cle == CleStatut, ct);
        var date = await contexte.ParametresLocaux.AsNoTracking().SingleOrDefaultAsync(p => p.Cle == CleDerniereConfirmation, ct);

        DateTime? derniereConfirmation = date?.Valeur is { } valeurDate &&
            DateTime.TryParse(valeurDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed
            : null;

        return (statut?.Valeur, derniereConfirmation);
    }

    public static async Task EcrireAsync(GenieSoftLocalDbContext contexte, string statut, DateTime maintenant, CancellationToken ct)
    {
        await EcrireParametreAsync(contexte, CleStatut, statut, ct);
        await EcrireParametreAsync(contexte, CleDerniereConfirmation, maintenant.ToString("o", CultureInfo.InvariantCulture), ct);
        await contexte.SaveChangesAsync(ct);
    }

    private static async Task EcrireParametreAsync(GenieSoftLocalDbContext contexte, string cle, string valeur, CancellationToken ct)
    {
        var parametre = await contexte.ParametresLocaux.SingleOrDefaultAsync(p => p.Cle == cle, ct);
        if (parametre is null)
        {
            contexte.ParametresLocaux.Add(new ParametreLocal(cle, valeur));
        }
        else
        {
            parametre.ChangerValeur(valeur);
        }
    }
}
