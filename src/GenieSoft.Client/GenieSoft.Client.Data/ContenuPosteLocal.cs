using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Client.Data;

/// <summary>Une autre école déjà présente dans la base du poste ; <see cref="Nom"/> est null quand seuls ses comptes ou ses élèves y sont.</summary>
public sealed record AutreEcoleSurLePoste(string? Nom);

/// <summary>
/// Ce que la base locale contient déjà, vérifié avant de rattacher le poste à une école (2026-10-28) : une base remplie pour l'école A,
/// rattachée par erreur à l'école B (fichier « poste.json » effacé, base gardée), mélangerait les deux écoles à la synchronisation.
/// </summary>
public static class ContenuPosteLocal
{
    /// <summary>L'autre école présente dans la base, ou null si elle est vide ou ne contient que <paramref name="etablissementId"/>.
    /// Les lignes supprimées comptent aussi : elles restent liées à leur école.</summary>
    public static async Task<AutreEcoleSurLePoste?> TrouverAutreEcoleAsync(GenieSoftLocalDbContext contexte, Guid etablissementId, CancellationToken ct)
    {
        var etablissement = await contexte.Etablissements.IgnoreQueryFilters()
            .Where(e => e.Id != etablissementId)
            .Select(e => new { e.Nom })
            .FirstOrDefaultAsync(ct);
        if (etablissement is not null)
            return new AutreEcoleSurLePoste(etablissement.Nom);

        var autresDonnees = await contexte.Utilisateurs.IgnoreQueryFilters().AnyAsync(u => u.EtablissementId != etablissementId, ct)
                            || await contexte.Eleves.IgnoreQueryFilters().AnyAsync(e => e.EtablissementId != etablissementId, ct);
        return autresDonnees ? new AutreEcoleSurLePoste(null) : null;
    }
}
