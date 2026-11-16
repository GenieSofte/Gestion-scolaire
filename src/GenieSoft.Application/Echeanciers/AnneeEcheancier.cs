using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Interfaces;

namespace GenieSoft.Application.Echeanciers;

/// <summary>Année scolaire d'un nouvel échéancier (RAPPORT.md §153) : celle demandée si elle appartient à l'école, sinon l'année active
/// (un ancien poste ou client ne l'envoie pas).</summary>
public static class AnneeEcheancier
{
    public static async Task<Guid> ResoudreAsync(
        IAnneeScolaireRepository annees, Guid etablissementId, Guid? demandee, DateTime maintenant, CancellationToken ct)
    {
        if (demandee is { } id && id != Guid.Empty)
        {
            return await annees.ObtenirParIdAsync(id, etablissementId, ct) is { EstSupprime: false }
                ? id
                : throw new RessourceReferenceeIntrouvableException("année scolaire");
        }

        return AnneeScolaire.Active(await annees.ObtenirToutesAsync(etablissementId, ct), maintenant)?.Id
               ?? throw new ErreurValidationException(["Aucune année scolaire n'est définie : créez-en une avant d'assigner des frais."]);
    }
}
